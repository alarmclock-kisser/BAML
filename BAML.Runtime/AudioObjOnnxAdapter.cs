using alarmclockkisser.MediaHandling;
using BAML.Core;
using Microsoft.ML.OnnxRuntime;
using RoFMLogger;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace BAML.Runtime
{
    /// <summary>
    /// Which feature representation the adapter should produce from an <see cref="AudioObj"/>.
    /// </summary>
    public enum AudioFeatureKind
    {
        /// <summary>Mel-spectrogram magnitudes [frames, melBands].</summary>
        Mel,
        /// <summary>Log-mel-spectrogram in dB [frames, melBands] (YAMNet/BirdNET style).</summary>
        LogMel,
        /// <summary>MFCC coefficients [frames, numCoefficients] (speaker models).</summary>
        Mfcc
    }

    /// <summary>
    /// Describes how the 2-D feature matrix is reshaped into the tensor layout
    /// the ONNX model expects.
    /// </summary>
    public sealed class OnnxTensorLayout
    {
        /// <summary>Batch dimension (usually 1 for single clips).</summary>
        public int BatchSize { get; init; } = 1;

        /// <summary>
        /// Channel dimension inserted before the feature axis
        /// (BirdNET uses 3 stacked copies of the mel-spectrogram).
        /// 0 or 1 = no extra channel dimension.
        /// </summary>
        public int Channels { get; init; } = 1;

        /// <summary>
        /// If true, the feature matrix is transposed to [features, time]
        /// (models like YAMNet expect [1, 40, 1560]-style shapes).
        /// </summary>
        public bool Transpose { get; init; }

        /// <summary>
        /// Number of mel bands / coefficients when the model expects a fixed
        /// input size; used to slice/pad the feature axis to exactly this length.
        /// 0 = keep whatever the extractor produced.
        /// </summary>
        public int FixedFeatureLength { get; init; }

        /// <summary>
        /// Maximum number of time frames to keep (truncates longer inputs).
        /// 0 = keep all frames.
        /// </summary>
        public int MaxFrames { get; init; }
    }

    /// <summary>
    /// Options controlling the AudioObj -> ONNX tensor conversion pipeline.
    /// </summary>
    public sealed class AudioToTensorOptions
    {
        /// <summary>Which feature representation to extract.</summary>
        public AudioFeatureKind Feature { get; init; } = AudioFeatureKind.LogMel;

        /// <summary>Resample target (Hz) before extraction. 0 = keep source rate.</summary>
        public int TargetSampleRate { get; init; }

        /// <summary>Downmix to mono before extraction.</summary>
        public bool Mono { get; init; } = true;

        /// <summary>Normalize peak to 1.0 before extraction.</summary>
        public bool Normalize { get; init; }

        /// <summary>Mel bands for mel/log-mel extraction.</summary>
        public int NumMelBands { get; init; } = 80;

        /// <summary>MFCC coefficients (only for <see cref="AudioFeatureKind.Mfcc"/>).</summary>
        public int NumMfccCoefficients { get; init; } = 13;

        /// <summary>FFT window size (power of two).</summary>
        public int FftSize { get; init; } = 2048;

        /// <summary>Hop length between frames.</summary>
        public int HopLength { get; init; } = 512;

        /// <summary>dB floor for log-mel conversion.</summary>
        public float FloorDb { get; init; } = -80f;

        /// <summary>How the 2-D matrix is reshaped into the model tensor layout.</summary>
        public OnnxTensorLayout Layout { get; init; } = new();
    }

    /// <summary>
    /// Converts an <see cref="AudioObj"/> into the float tensor layout an ONNX
    /// audio model expects, optionally running AudioProcessor steps
    /// (resample / mono / normalize) first.
    /// </summary>
    public sealed class AudioObjOnnxAdapter
    {
        private readonly AudioProcessor _audioProcessor;
        private readonly RollingFileMemoryLogger? _logger;

        /// <summary>
        /// Creates a new adapter.
        /// </summary>
        /// <param name="audioProcessor">Optional processor for the preprocessing steps; a new one is created when null.</param>
        /// <param name="logger">Optional logger; a default instance is created when null.</param>
        public AudioObjOnnxAdapter(AudioProcessor? audioProcessor = null, RollingFileMemoryLogger? logger = null)
        {
            _audioProcessor = audioProcessor ?? new AudioProcessor();
            _logger = logger ?? new RollingFileMemoryLogger();
        }

        /// <summary>
        /// Converts an <see cref="AudioObj"/> into a named float tensor dictionary
        /// ready for <see cref="OnnxInferenceSession.RunAsync(IDictionary{string, OrtValue}, CancellationToken)"/>.
        /// </summary>
        /// <param name="audioObj">The source audio.</param>
        /// <param name="inputName">The model's input name (e.g. "input").</param>
        /// <param name="options">Pipeline options (feature kind, layout, preprocessing).</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Dictionary with the single input tensor under <paramref name="inputName"/>.</returns>
        public async Task<IDictionary<string, OrtValue>> ToTensorAsync(
            AudioObj audioObj,
            string inputName,
            AudioToTensorOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(audioObj);
            ArgumentException.ThrowIfNullOrEmpty(inputName);

            options ??= new AudioToTensorOptions();

            var features = await ExtractFeaturesAsync(audioObj, options, cancellationToken);

            var tensorData = ReshapeToLayout(features, options.Layout);
            var shape = ComputeShape(tensorData, features, options.Layout);

            _logger?.LogInfo($"AudioObj '{audioObj.Name}' -> tensor [{string.Join(", ", shape)}] ({options.Feature}, {features.GetLength(0)} frames)");

            var tensor = OrtValue.CreateTensorValueFromMemory(tensorData, shape);
            return new Dictionary<string, OrtValue> { [inputName] = tensor };
        }

        /// <summary>
        /// Converts an <see cref="AudioObj"/> and runs inference in one step.
        /// The returned OrtValues are owned by the caller and must be disposed.
        /// </summary>
        /// <param name="audioObj">The source audio.</param>
        /// <param name="session">A loaded inference session (must have at least one input).</param>
        /// <param name="options">Pipeline options; the first model input name is used unless overridden.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Raw model outputs keyed by output name.</returns>
        public async Task<Dictionary<string, OrtValue>> RunAsync(
            AudioObj audioObj,
            OnnxInferenceSession session,
            AudioToTensorOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(audioObj);
            ArgumentNullException.ThrowIfNull(session);

            var inputName = session.InputNames.FirstOrDefault()
                ?? throw new InvalidOperationException("Session has no input names");

            var inputs = await ToTensorAsync(audioObj, inputName, options, cancellationToken);
            return await session.RunAsync(inputs, cancellationToken);
        }

        /// <summary>
        /// Extracts the 2-D feature matrix from the audio according to the options
        /// (preprocessing + mel/log-mel/MFCC).
        /// </summary>
        public async Task<float[,]> ExtractFeaturesAsync(
            AudioObj audioObj,
            AudioToTensorOptions options,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(audioObj);
            ArgumentNullException.ThrowIfNull(options);

            var processed = audioObj;

            // Preprocessing: resample -> mono -> normalize.
            if (options.TargetSampleRate > 0 && audioObj.SampleRate != options.TargetSampleRate)
            {
                await _audioProcessor.ResampleAsync(audioObj, options.TargetSampleRate);
                processed = audioObj;
            }

            if (options.Mono && audioObj.Channels > 1)
            {
                await _audioProcessor.DownmixToMonoAsync(audioObj);
            }

            if (options.Normalize)
            {
                await _audioProcessor.NormalizeAsync(audioObj);
            }

            cancellationToken.ThrowIfCancellationRequested();

            return options.Feature switch
            {
                AudioFeatureKind.Mel => await _audioProcessor.ExtractMelSpectrogramAsync(
                    audioObj, options.NumMelBands, options.FftSize, options.HopLength),

                AudioFeatureKind.LogMel => await _audioProcessor.ExtractLogMelSpectrogramAsync(
                    audioObj, options.NumMelBands, options.FftSize, options.HopLength, floorDb: options.FloorDb),

                AudioFeatureKind.Mfcc => await _audioProcessor.ExtractMFCCAsync(
                    audioObj, options.NumMfccCoefficients, options.NumMelBands, options.FftSize, options.HopLength),

                _ => throw new ArgumentOutOfRangeException(nameof(options), options.Feature, "Unknown feature kind")
            };
        }

        /// <summary>
        /// Applies the layout (channel stacking / transpose / slicing / padding)
        /// to the 2-D feature matrix and flattens it to a 1-D float array in the
        /// correct order.
        /// </summary>
        private static float[] ReshapeToLayout(float[,] features, OnnxTensorLayout layout)
        {
            var frames = features.GetLength(0);
            var bands = features.GetLength(1);

            // Slice/pad the feature axis to FixedFeatureLength.
            if (layout.FixedFeatureLength > 0 && layout.FixedFeatureLength != bands)
            {
                var adjusted = new float[frames, layout.FixedFeatureLength];
                var copyBands = Math.Min(bands, layout.FixedFeatureLength);
                for (var f = 0; f < frames; f++)
                {
                    for (var b = 0; b < copyBands; b++)
                    {
                        adjusted[f, b] = features[f, b];
                    }
                }
                features = adjusted;
                bands = layout.FixedFeatureLength;
            }

            // Truncate frames.
            if (layout.MaxFrames > 0 && frames > layout.MaxFrames)
            {
                var truncated = new float[layout.MaxFrames, bands];
                Array.Copy(features, truncated, layout.MaxFrames * bands);
                features = truncated;
                frames = layout.MaxFrames;
            }

            var channels = Math.Max(1, layout.Channels);

            if (layout.Transpose)
            {
                // [channels, bands, frames] flattened.
                var result = new float[channels * bands * frames];
                for (var c = 0; c < channels; c++)
                {
                    for (var b = 0; b < bands; b++)
                    {
                        for (var f = 0; f < frames; f++)
                        {
                            result[(c * bands * frames) + (b * frames) + f] = features[f, b];
                        }
                    }
                }
                return result;
            }

            // [channels, frames, bands] flattened.
            var resultDefault = new float[channels * frames * bands];
            for (var c = 0; c < channels; c++)
            {
                for (var f = 0; f < frames; f++)
                {
                    for (var b = 0; b < bands; b++)
                    {
                        resultDefault[(c * frames * bands) + (f * bands) + b] = features[f, b];
                    }
                }
            }
            return resultDefault;
        }

        /// <summary>
        /// Computes the tensor shape [batch, channels, ...] from the layout and the
        /// original feature matrix dimensions (after slicing/truncation).
        /// </summary>
        private static long[] ComputeShape(float[] data, float[,] features, OnnxTensorLayout layout)
        {
            var batch = Math.Max(1, layout.BatchSize);
            var channels = Math.Max(1, layout.Channels);
            var frames = features.GetLength(0);
            var bands = features.GetLength(1);

            if (layout.Transpose)
            {
                // [batch, channels, bands, frames] (e.g. YAMNet-style [1, 40, 1560]).
                return new long[] { batch, channels, bands, frames };
            }

            // [batch, channels, frames, bands] (e.g. BirdNET-style [1, 3, 96, 128]).
            return new long[] { batch, channels, frames, bands };
        }
    }
}