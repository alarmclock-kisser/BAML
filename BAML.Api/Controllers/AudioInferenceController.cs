using Microsoft.AspNetCore.Mvc;
using Microsoft.ML.OnnxRuntime;
using alarmclockkisser.MediaHandling;
using BAML.Runtime;
using RoFMLogger;

namespace BAML.Api.Controllers
{
    /// <summary>
    /// Controller for running ONNX audio inference on uploaded audio objects.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class AudioInferenceController : ControllerBase
    {
        private readonly AudioCollection _audioCollection;
        private readonly DirectMlService _directMlService;
        private readonly AudioObjOnnxAdapter _adapter;
        private readonly RollingFileMemoryLogger _logger;

        public AudioInferenceController(
            AudioCollection audioCollection,
            DirectMlService directMlService,
            RollingFileMemoryLogger logger)
        {
            _audioCollection = audioCollection ?? throw new ArgumentNullException(nameof(audioCollection));
            _directMlService = directMlService ?? throw new ArgumentNullException(nameof(directMlService));
            _logger = logger ?? new RollingFileMemoryLogger();
            _adapter = new AudioObjOnnxAdapter(logger: logger);
        }

        /// <summary>
        /// Runs inference on an uploaded audio object using a specific or default session.
        /// The audio is transformed into the tensor layout the model expects,
        /// then inference is run and results returned.
        /// </summary>
        [HttpPost("run")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [Tags("Audio Inference")]
        public async Task<ActionResult<AudioInferenceResponse>> RunAsync(
            [FromBody] AudioInferenceRequest request,
            CancellationToken cancellationToken)
        {
            var startTime = DateTime.UtcNow;

            try
            {
                _logger.LogInfo($"Audio inference request: AudioId={request.AudioId}, SessionId={request.SessionId?.ToString() ?? "auto"}");

                // 1. Find the audio object.
                var audioObj = _audioCollection[request.AudioId];
                if (audioObj == null)
                {
                    _logger.LogError($"Audio object not found: {request.AudioId}");
                    return NotFound($"Audio object '{request.AudioId}' not found. Upload it first via MediaController.");
                }

                // 2. Find the session (specific or fallback to first active).
                var session = ResolveSession(request.SessionId);
                if (session == null)
                {
                    _logger.LogError("No active session available. Load a model first via OnnxModelController.");
                    return BadRequest("No active inference session. Load a model via POST /api/OnnxModel/repositories/{repoId}/load first.");
                }

                if (!session.IsActive)
                {
                    _logger.LogError($"Session {session.Id} is not active");
                    return BadRequest($"Session '{session.Id}' is not active.");
                }

                // 3. Build tensor options from the request.
                var options = new AudioToTensorOptions
                {
                    Feature = request.Feature,
                    TargetSampleRate = request.TargetSampleRate,
                    Mono = request.Mono,
                    Normalize = request.Normalize,
                    NumMelBands = request.NumMelBands,
                    NumMfccCoefficients = request.NumMfccCoefficients,
                    FftSize = request.FftSize,
                    HopLength = request.HopLength,
                    FloorDb = request.FloorDb,
                    Layout = new OnnxTensorLayout
                    {
                        Channels = request.Channels,
                        Transpose = request.Transpose,
                        FixedFeatureLength = request.FixedFeatureLength,
                        MaxFrames = request.MaxFrames
                    }
                };

                _logger.LogInfo($"Processing audio '{audioObj.Name}' ({audioObj.SampleRate}Hz, {audioObj.Length} samples, {audioObj.Channels}ch) " +
                    $"with feature={request.Feature}, melBands={request.NumMelBands}, fft={request.FftSize}, hop={request.HopLength}");

                // 4. Run inference via the adapter.
                var outputs = await _adapter.RunAsync(audioObj, session, options, cancellationToken);

                // 5. Build response.
                var response = new AudioInferenceResponse
                {
                    SessionId = session.Id,
                    AudioId = request.AudioId,
                    InputNames = session.InputNames,
                    OutputNames = session.OutputNames,
                    Outputs = ExtractTensorOutputs(outputs),
                    ProcessedAt = startTime,
                    DurationMs = (long)(DateTime.UtcNow - startTime).TotalMilliseconds
                };

                _logger.LogInfo($"Inference completed in {response.DurationMs}ms. Outputs: {string.Join(", ", outputs.Keys)}");

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Audio inference failed: {ex.Message}");
                return StatusCode(StatusCodes.Status500InternalServerError, $"Inference failed: {ex.Message}");
            }
        }

        /// <summary>
        /// Runs inference and returns the raw tensor shapes (without data) for quick inspection.
        /// </summary>
        [HttpPost("inspect")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [Tags("Audio Inference")]
        public async Task<ActionResult<object>> InspectAsync(
            [FromBody] AudioInferenceRequest request,
            CancellationToken cancellationToken)
        {
            try
            {
                var audioObj = _audioCollection[request.AudioId];
                if (audioObj == null)
                {
                    return NotFound($"Audio object '{request.AudioId}' not found.");
                }

                var session = ResolveSession(request.SessionId);
                if (session == null || !session.IsActive)
                {
                    return BadRequest("No active session available.");
                }

                var options = BuildOptions(request);
                var features = await _adapter.ExtractFeaturesAsync(audioObj, options, cancellationToken);

                return Ok(new
                {
                    audioId = request.AudioId,
                    audioName = audioObj.Name,
                    sampleRate = audioObj.SampleRate,
                    length = audioObj.Length,
                    channels = audioObj.Channels,
                    featureKind = request.Feature.ToString(),
                    featureShape = new[] { features.GetLength(0), features.GetLength(1) },
                    tensorLayout = new
                    {
                        channels = request.Channels,
                        transpose = request.Transpose,
                        fixedFeatureLength = request.FixedFeatureLength,
                        maxFrames = request.MaxFrames
                    },
                    sessionInputs = session.InputNames,
                    sessionOutputs = session.OutputNames
                });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Inspect failed: {ex.Message}");
                return StatusCode(StatusCodes.Status500InternalServerError, $"Inspect failed: {ex.Message}");
            }
        }

        /// <summary>
        /// Lists all audio objects available for inference.
        /// </summary>
        [HttpGet("audios")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [Tags("Audio Inference")]
        public ActionResult<List<object>> ListAudios()
        {
            try
            {
                var audios = _audioCollection.Audios.Select(a => (object)new
                {
                    id = a.Id,
                    name = a.Name,
                    sampleRate = a.SampleRate,
                    length = a.Length,
                    channels = a.Channels,
                    bitDepth = a.BitDepth
                }).ToList();

                return Ok(audios);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error listing audios: {ex.Message}");
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error: {ex.Message}");
            }
        }

        /// <summary>
        /// Lists all active inference sessions available for audio inference.
        /// </summary>
        [HttpGet("sessions")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [Tags("Audio Inference")]
        public ActionResult<List<object>> ListSessions()
        {
            try
            {
                var sessions = _directMlService.Sessions.Values
                    .Where(s => s.IsActive)
                    .Select(s => (object)new
                    {
                        id = s.Id,
                        modelFile = System.IO.Path.GetFileName(s.ModelPath ?? "unknown"),
                        deviceName = s.Device.Name,
                        provider = s.Options.PreferredProvider.ToString(),
                        inputs = s.InputNames,
                        outputs = s.OutputNames
                    }).ToList();

                return Ok(sessions);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error listing sessions: {ex.Message}");
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error: {ex.Message}");
            }
        }

        private OnnxInferenceSession? ResolveSession(Guid? sessionId)
        {
            if (sessionId.HasValue)
            {
                return _directMlService.GetSession(sessionId.Value);
            }

            // Fallback: first active session.
            return _directMlService.Sessions.Values.FirstOrDefault(s => s.IsActive);
        }

        private static AudioToTensorOptions BuildOptions(AudioInferenceRequest request)
        {
            return new AudioToTensorOptions
            {
                Feature = request.Feature,
                TargetSampleRate = request.TargetSampleRate,
                Mono = request.Mono,
                Normalize = request.Normalize,
                NumMelBands = request.NumMelBands,
                NumMfccCoefficients = request.NumMfccCoefficients,
                FftSize = request.FftSize,
                HopLength = request.HopLength,
                FloorDb = request.FloorDb,
                Layout = new OnnxTensorLayout
                {
                    Channels = request.Channels,
                    Transpose = request.Transpose,
                    FixedFeatureLength = request.FixedFeatureLength,
                    MaxFrames = request.MaxFrames
                }
            };
        }

        private static Dictionary<string, TensorOutput> ExtractTensorOutputs(Dictionary<string, OrtValue> outputs)
        {
            var result = new Dictionary<string, TensorOutput>();

            foreach (var (name, ortValue) in outputs)
            {
                try
                {
                    // ORT 1.32.0: Use GetTensorDataAsSpan<float> for float tensors.
                    var span = ortValue.GetTensorDataAsSpan<float>();
                    var shapeInfo = ortValue.GetTensorTypeAndShape();
                    var shape = shapeInfo.Shape.Select(d => (long)d).ToArray();

                    result[name] = new TensorOutput
                    {
                        Shape = shape,
                        Data = span.ToArray(),
                        ElementType = "float"
                    };
                }
                catch
                {
                    // If extraction fails (e.g. not a float tensor), return empty.
                    result[name] = new TensorOutput
                    {
                        Shape = [],
                        Data = [],
                        ElementType = "extraction-failed"
                    };
                }
            }

            return result;
        }
    }
}