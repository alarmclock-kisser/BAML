using alarmclockkisser.MediaHandling;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BAML.Core
{
    /// <summary>
    /// Provides audio preprocessing operations (normalization, channel handling,
    /// resampling, chunking and padding) for <see cref="AudioObj"/> instances,
    /// plus feature extraction for ONNX models (mel-spectrogram, log-mel, MFCC).
    /// All methods run their CPU-bound work on the thread pool via Task.Run,
    /// so they never block the calling (UI/request) thread.
    /// </summary>
    public class AudioProcessor
    {
        /// <summary>Maximum number of worker threads used for parallel processing.</summary>
        private static readonly int MaxWorkers = Math.Max(1, Environment.ProcessorCount);

        #region Basic Processing
        /// <summary>
        /// Normalizes the audio so that the maximum absolute amplitude reaches the target level.
        /// Runs on the MediaHandling thread pool (AudioObj.NormalizeAsync).
        /// </summary>
        /// <param name="audioObj">The audio to normalize.</param>
        /// <param name="targetLevel">The desired peak level (1.0 = full scale).</param>
        /// <returns>The normalized samples as interleaved float values.</returns>
        public async Task<float[]> NormalizeAsync(AudioObj audioObj, float targetLevel = 1.0f)
        {
            ArgumentNullException.ThrowIfNull(audioObj);

            await audioObj.NormalizeAsync(targetLevel);

            return audioObj.Data;
        }

        /// <summary>
        /// Downmixes the audio to mono via MediaHandling's rechannel support and
        /// returns the resulting samples.
        /// </summary>
        /// <param name="audioObj">The audio to convert.</param>
        /// <returns>Mono sample array; empty when the conversion failed.</returns>
        public async Task<float[]> DownmixToMonoAsync(AudioObj audioObj)
        {
            ArgumentNullException.ThrowIfNull(audioObj);

            var ok = await audioObj.RechannelAsync(1);

            return ok ? audioObj.Data : Array.Empty<float>();
        }

        /// <summary>
        /// Splits the interleaved audio into per-channel sample arrays.
        /// When <paramref name="channels"/> is given, the audio is rechanneled to
        /// that count first; otherwise the current channel count is used.
        /// The channels are de-interleaved in parallel.
        /// </summary>
        /// <param name="audioObj">The audio to split.</param>
        /// <param name="channels">Optional target channel count (1 = mono, 2 = stereo).</param>
        /// <returns>One sample array per channel, in channel order.</returns>
        public async Task<IEnumerable<float[]>> SplitChannelsAsync(AudioObj audioObj, int? channels = null)
        {
            ArgumentNullException.ThrowIfNull(audioObj);

            if (channels is > 0 && channels.Value != audioObj.Channels)
            {
                await audioObj.RechannelAsync(channels.Value);
            }

            var data = audioObj.Data;
            var channelCount = audioObj.Channels;

            if (channelCount <= 0 || data.Length == 0)
            {
                return Array.Empty<float[]>();
            }

            // De-interleave all channels in parallel.
            var result = new float[channelCount][];
            await Task.WhenAll(Enumerable.Range(0, channelCount)
                .Select(ch => Task.Run(() =>
                {
                    var channelData = new float[data.Length / channelCount];
                    for (var i = 0; i < channelData.Length; i++)
                    {
                        channelData[i] = data[(i * channelCount) + ch];
                    }
                    return channelData;
                }))
                .Select((task, ch) => task.ContinueWith(t => result[ch] = t.Result)));

            return result;
        }

        /// <summary>
        /// Extracts a single channel from the interleaved audio without touching
        /// the source object.
        /// </summary>
        /// <param name="audioObj">The audio to read from.</param>
        /// <param name="channelIndex">Zero-based channel index.</param>
        /// <returns>The de-interleaved channel samples; empty on invalid index.</returns>
        public async Task<float[]> SeparateChannelAsync(AudioObj audioObj, int channelIndex = 0)
        {
            ArgumentNullException.ThrowIfNull(audioObj);

            var data = audioObj.Data;
            var channelCount = audioObj.Channels;

            if (channelIndex < 0 || channelIndex >= channelCount || data.Length == 0)
            {
                return Array.Empty<float>();
            }

            return await Task.Run(() =>
            {
                var channelData = new float[data.Length / channelCount];
                for (var i = 0; i < channelData.Length; i++)
                {
                    channelData[i] = data[(i * channelCount) + channelIndex];
                }
                return channelData;
            });
        }

        /// <summary>
        /// Resamples the audio to the target sample rate via MediaHandling's
        /// ResampleAsync and returns the converted samples.
        /// </summary>
        /// <param name="audioObj">The audio to resample.</param>
        /// <param name="targetSampleRate">Target sample rate in Hertz (e.g. 44100, 16000).</param>
        /// <returns>Resampled samples; empty when the rate is unchanged or conversion failed.</returns>
        public async Task<float[]> ResampleAsync(AudioObj audioObj, int targetSampleRate = 44100)
        {
            ArgumentNullException.ThrowIfNull(audioObj);

            if (targetSampleRate <= 0 || audioObj.SampleRate == targetSampleRate)
            {
                return audioObj.Data;
            }

            await audioObj.ResampleAsync(targetSampleRate);

            return audioObj.Data;
        }

        /// <summary>
        /// Splits the audio into fixed-size chunks with the given overlap.
        /// The last chunk is zero-padded to the full chunk size (MediaHandling GetChunks).
        /// </summary>
        /// <param name="audioObj">The audio to chunk.</param>
        /// <param name="chunkSize">Number of samples per chunk; must be positive.</param>
        /// <param name="overlap">Overlap factor in [0, 1) between consecutive chunks.</param>
        /// <returns>The chunks as an array of sample arrays.</returns>
        public async Task<IEnumerable<float[]>> MakeChunksAsync(AudioObj audioObj, int chunkSize = 1024, float overlap = 0.0f)
        {
            ArgumentNullException.ThrowIfNull(audioObj);

            return await Task.Run(() => audioObj.GetChunks(chunkSize, overlap, keepData: true));
        }

        /// <summary>
        /// Pads the trailing samples with zeros so that the total length is a
        /// multiple of <paramref name="targetLength"/> (i.e. rounded up to the
        /// next multiple). If the length already is an exact multiple, the audio
        /// is returned unchanged.
        /// </summary>
        /// <param name="audioObj">The audio to pad.</param>
        /// <param name="targetLength">The block size; the result length becomes ceil(length / targetLength) * targetLength.</param>
        /// <returns>The zero-padded sample array whose length is a multiple of <paramref name="targetLength"/>.</returns>
        public async Task<float[]> PadTrailingZerosAsync(AudioObj audioObj, int targetLength = 1536)
        {
            ArgumentNullException.ThrowIfNull(audioObj);

            if (targetLength <= 0)
            {
                return Array.Empty<float>();
            }

            return await Task.Run(() =>
            {
                var data = audioObj.Data;

                // Already an exact multiple -> nothing to do.
                if (data.Length % targetLength == 0)
                {
                    return data;
                }

                var paddedLength = ((data.Length / targetLength) + 1) * targetLength;

                var result = new float[paddedLength];
                Array.Copy(data, result, data.Length);
                return result;
            });
        }

        #endregion

        #region Feature Extraction (Mel / Log-Mel / MFCC)

        /// <summary>
        /// Computes a mel-spectrogram of the audio: STFT magnitude mapped onto
        /// <paramref name="numMelBands"/> triangular mel filters.
        /// </summary>
        /// <param name="audioObj">The source audio (resampled/normalized beforehand if desired).</param>
        /// <param name="numMelBands">Number of mel frequency bands (typical: 40, 64, 80, 128).</param>
        /// <param name="fftSize">FFT window size in samples (must be a power of two; typical: 1024, 2048).</param>
        /// <param name="hopLength">Hop size between consecutive frames (typical: fftSize / 4).</param>
        /// <param name="sampleRate">Sample rate of the audio (default: use audioObj.SampleRate).</param>
        /// <returns>Matrix [timeFrames, numMelBands] of mel magnitudes.</returns>
        public async Task<float[,]> ExtractMelSpectrogramAsync(
            AudioObj audioObj,
            int numMelBands = 80,
            int fftSize = 2048,
            int hopLength = 512,
            int? sampleRate = null)
        {
            ArgumentNullException.ThrowIfNull(audioObj);

            var sr = sampleRate ?? audioObj.SampleRate;
            return await Task.Run(() => ComputeMelSpectrogram(audioObj.Data, sr, numMelBands, fftSize, hopLength));
        }

        /// <summary>
        /// Computes a log-mel-spectrogram: mel magnitudes converted to decibels
        /// (10 * log10) with a small floor to avoid log(0). This is the standard
        /// input for models like YAMNet / BirdNET.
        /// </summary>
        /// <param name="audioObj">The source audio.</param>
        /// <param name="numMelBands">Number of mel frequency bands (typical: 40, 64, 80, 128).</param>
        /// <param name="fftSize">FFT window size in samples (power of two; typical: 1024, 2048).</param>
        /// <param name="hopLength">Hop size between consecutive frames (typical: fftSize / 4).</param>
        /// <param name="sampleRate">Sample rate of the audio (default: use audioObj.SampleRate).</param>
        /// <param name="floorDb">Minimum value in dB to clamp to (default: -80).</param>
        /// <returns>Matrix [timeFrames, numMelBands] of log-mel values.</returns>
        public async Task<float[,]> ExtractLogMelSpectrogramAsync(
            AudioObj audioObj,
            int numMelBands = 80,
            int fftSize = 2048,
            int hopLength = 512,
            int? sampleRate = null,
            float floorDb = -80f)
        {
            var mel = await ExtractMelSpectrogramAsync(audioObj, numMelBands, fftSize, hopLength, sampleRate);

            return await Task.Run(() =>
            {
                var result = new float[mel.GetLength(0), mel.GetLength(1)];
                for (var frame = 0; frame < mel.GetLength(0); frame++)
                {
                    for (var band = 0; band < mel.GetLength(1); band++)
                    {
                        var magnitude = Math.Max(mel[frame, band], 1e-10f);
                        result[frame, band] = (float)(10.0 * Math.Log10(magnitude));
                        if (result[frame, band] < floorDb)
                        {
                            result[frame, band] = floorDb;
                        }
                    }
                }
                return result;
            });
        }

        /// <summary>
        /// Computes MFCCs (Mel-frequency cepstral coefficients) from the audio:
        /// log-mel-spectrogram -> DCT-II -> keep the first <paramref name="numCoefficients"/> coefficients.
        /// Typical input for speaker/voice models (VoxCeleo, etc.).
        /// </summary>
        /// <param name="audioObj">The source audio.</param>
        /// <param name="numCoefficients">Number of MFCCs to keep per frame (typical: 13, 20, 40).</param>
        /// <param name="numMelBands">Number of mel bands used for the filterbank (typical: 26, 40).</param>
        /// <param name="fftSize">FFT window size in samples (power of two; typical: 512, 1024).</param>
        /// <param name="hopLength">Hop size between consecutive frames (typical: fftSize / 2, e.g. 160 for 16 kHz).</param>
        /// <param name="sampleRate">Sample rate of the audio (default: use audioObj.SampleRate).</param>
        /// <returns>Matrix [timeFrames, numCoefficients] of MFCC values.</returns>
        public async Task<float[,]> ExtractMFCCAsync(
            AudioObj audioObj,
            int numCoefficients = 13,
            int numMelBands = 40,
            int fftSize = 1024,
            int hopLength = 160,
            int? sampleRate = null)
        {
            var logMel = await ExtractLogMelSpectrogramAsync(audioObj, numMelBands, fftSize, hopLength, sampleRate);

            return await Task.Run(() => ComputeMFCC(logMel, numCoefficients));
        }

        #endregion

        #region DSP Internals (STFT / FFT / Mel / DCT)

        /// <summary>
        /// Computes the mel-spectrogram matrix [timeFrames, numMelBands] from raw samples.
        /// </summary>
        private static float[,] ComputeMelSpectrogram(float[] samples, int sampleRate, int numMelBands, int fftSize, int hopLength)
        {
            var window = HannWindow(fftSize);
            var filterbank = BuildMelFilterbank(sampleRate, fftSize, numMelBands);

            var numFrames = (samples.Length - fftSize) / hopLength + 1;
            if (numFrames <= 0)
            {
                return new float[0, numMelBands];
            }

            var result = new float[numFrames, numMelBands];

            // Process frames in parallel chunks across workers.
            var framesPerWorker = Math.Max(1, numFrames / MaxWorkers);
            var tasks = new List<Task>();

            for (var start = 0; start < numFrames; start += framesPerWorker)
            {
                var end = Math.Min(start + framesPerWorker, numFrames);
                var localStart = start;
                var localEnd = end;

                tasks.Add(Task.Run(() =>
                {
                    var re = new double[fftSize];
                    var im = new double[fftSize];

                    for (var frame = localStart; frame < localEnd; frame++)
                    {
                        var offset = frame * hopLength;

                        // Apply window.
                        for (var i = 0; i < fftSize; i++)
                        {
                            var sample = (offset + i) < samples.Length ? samples[offset + i] : 0f;
                            re[i] = sample * window[i];
                            im[i] = 0;
                        }

                        FFT(re, im);

                        // Power spectrum -> mel magnitudes.
                        for (var band = 0; band < numMelBands; band++)
                        {
                            var sum = 0.0;
                            var bins = filterbank[band];
                            for (var b = 0; b < bins.Length; b++)
                            {
                                var bin = bins[b];
                                var mag = re[bin] * re[bin] + im[bin] * im[bin];
                                sum += Math.Sqrt(mag);
                            }
                            result[frame, band] = (float)sum;
                        }
                    }
                }));
            }

            Task.WaitAll(tasks.ToArray());
            return result;
        }

        /// <summary>
        /// Builds the mel filterbank: for each band, the list of FFT-bin indices
        /// covered by its triangular filter.
        /// </summary>
        private static int[][] BuildMelFilterbank(int sampleRate, int fftSize, int numMelBands)
        {
            var numBins = fftSize / 2 + 1;
            var filterbank = new int[numMelBands][];

            // Mel scale: 2595 * log10(1 + f / 700).
            double hzToMel(double hz) => 2595.0 * Math.Log10(1.0 + hz / 700.0);
            double melToHz(double mel) => 700.0 * (Math.Pow(10.0, mel / 2595.0) - 1.0);

            var nyquist = sampleRate / 2.0;
            var melMin = hzToMel(0);
            var melMax = hzToMel(nyquist);

            for (var band = 0; band < numMelBands; band++)
            {
                // Triangle points in mel space: [left, center, right].
                var melLow = melMin + (melMax - melMin) * band / numMelBands;
                var melCenter = melMin + (melMax - melMin) * (band + 0.5) / numMelBands;
                var melHigh = melMin + (melMax - melMin) * (band + 1) / numMelBands;

                var hzLow = melToHz(melLow);
                var hzCenter = melToHz(melCenter);
                var hzHigh = melToHz(melHigh);

                var bins = new List<int>();
                for (var bin = 0; bin < numBins; bin++)
                {
                    var hz = bin * (double)sampleRate / fftSize;
                    var weight = TriangleWeight(hz, hzLow, hzCenter, hzHigh);
                    if (weight > 0)
                    {
                        bins.Add(bin);
                    }
                }

                filterbank[band] = bins.ToArray();
            }

            return filterbank;
        }

        /// <summary>
        /// Triangular filter weight at frequency hz between the three mel points.
        /// </summary>
        private static double TriangleWeight(double hz, double low, double center, double high)
        {
            if (hz <= low || hz >= high)
            {
                return 0;
            }

            if (hz < center)
            {
                return (hz - low) / (center - low);
            }

            return (high - hz) / (high - center);
        }

        /// <summary>
        /// Generates a Hann window of the given size.
        /// </summary>
        private static double[] HannWindow(int size)
        {
            var window = new double[size];
            for (var i = 0; i < size; i++)
            {
                window[i] = 0.5 * (1.0 - Math.Cos(2.0 * Math.PI * i / (size - 1)));
            }
            return window;
        }

        /// <summary>
        /// In-place iterative radix-2 Cooley-Tukey FFT. Size must be a power of two.
        /// </summary>
        private static void FFT(double[] re, double[] im)
        {
            var n = re.Length;
            if (n <= 1)
            {
                return;
            }

            // Bit-reversal permutation.
            for (int i = 1, j = 0; i < n; i++)
            {
                int bit = n >> 1;
                for (; (j & bit) != 0; bit >>= 1)
                {
                    j ^= bit;
                }
                j |= bit;

                if (i < j)
                {
                    (re[i], re[j]) = (re[j], re[i]);
                    (im[i], im[j]) = (im[j], im[i]);
                }
            }

            // Butterfly stages.
            for (var len = 2; len <= n; len <<= 1)
            {
                var angle = -2.0 * Math.PI / len;
                var wRe = Math.Cos(angle);
                var wIm = Math.Sin(angle);

                for (var i = 0; i < n; i += len)
                {
                    var curRe = 1.0;
                    var curIm = 0.0;

                    for (var j = 0; j < len / 2; j++)
                    {
                        var uRe = re[i + j];
                        var uIm = im[i + j];
                        var vRe = re[i + j + len / 2] * curRe - im[i + j + len / 2] * curIm;
                        var vIm = re[i + j + len / 2] * curIm + im[i + j + len / 2] * curRe;

                        re[i + j] = uRe + vRe;
                        im[i + j] = uIm + vIm;
                        re[i + j + len / 2] = uRe - vRe;
                        im[i + j + len / 2] = uIm - vIm;

                        var nextRe = curRe * wRe - curIm * wIm;
                        curIm = curRe * wIm + curIm * wRe;
                        curRe = nextRe;
                    }
                }
            }
        }

        /// <summary>
        /// Computes MFCCs via DCT-II of the log-mel matrix, keeping the first
        /// <paramref name="numCoefficients"/> coefficients per frame.
        /// </summary>
        private static float[,] ComputeMFCC(float[,] logMel, int numCoefficients)
        {
            var frames = logMel.GetLength(0);
            var bands = logMel.GetLength(1);
            var result = new float[frames, numCoefficients];

            for (var frame = 0; frame < frames; frame++)
            {
                // Pre-fill row into a vector for DCT.
                var row = new double[bands];
                for (var b = 0; b < bands; b++)
                {
                    row[b] = logMel[frame, b];
                }

                // DCT-II: X[k] = sum_n x[n] * cos(pi * (n + 0.5) * k / N).
                for (var k = 0; k < numCoefficients; k++)
                {
                    var sum = 0.0;
                    for (var n = 0; n < bands; n++)
                    {
                        sum += row[n] * Math.Cos(Math.PI * (n + 0.5) * k / bands);
                    }
                    result[frame, k] = (float)sum;
                }
            }

            return result;
        }

        #endregion
    }
}