using Microsoft.AspNetCore.Mvc;
using Microsoft.ML.OnnxRuntime;
using BAML.Runtime;
using Microsoft.Extensions.Logging;

namespace BAML.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DirectMlController : ControllerBase
    {
        private readonly ILogger<DirectMlController> _logger;
        private readonly DirectMlService _directMlService;

        public DirectMlController(ILogger<DirectMlController> logger, DirectMlService directMlService)
        {
            _logger = logger;
            _directMlService = directMlService;
        }

        /// <summary>
        /// Initialize the service and detect available ONNX execution provider devices.
        /// Optional – the service initializes itself lazily on first access anyway.
        /// </summary>
        [HttpPost("initialize")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult> InitializeAsync(CancellationToken cancellationToken)
        {
            try
            {
                _logger.LogInformation("Initializing DirectML service");

                var success = await _directMlService.InitializeAsync(cancellationToken);

                if (!success)
                {
                    _logger.LogError("Failed to initialize DirectML service");
                    return StatusCode(StatusCodes.Status500InternalServerError, "Failed to initialize DirectML service");
                }

                var devices = _directMlService.Devices.Select(d => new
                {
                    id = d.Id,
                    index = d.Index,
                    name = d.Name,
                    vendor = d.Vendor,
                    providerType = d.ProviderType.ToString(),
                    memoryMB = d.MemoryMB,
                    deviceType = d.DeviceType,
                    isInitialized = d.IsInitialized,
                    createdAt = d.CreatedAt
                });

                _logger.LogInformation("DirectML service initialized with {DeviceCount} device(s)", _directMlService.Devices.Count);

                return Ok(new { devices });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error initializing DirectML service");
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error: {ex.Message}");
            }
        }

        /// <summary>
        /// List all detected ONNX execution provider devices.
        /// </summary>
        [HttpGet("devices")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<ActionResult<List<object>>> GetDevicesAsync()
        {
            try
            {
                var devices = await _directMlService.GetDevicesAsync();

                var result = devices.Select(d => (object)new
                {
                    id = d.Id,
                    index = d.Index,
                    name = d.Name,
                    vendor = d.Vendor,
                    providerType = d.ProviderType.ToString(),
                    memoryMB = d.MemoryMB,
                    deviceType = d.DeviceType,
                    isInitialized = d.IsInitialized,
                    createdAt = d.CreatedAt
                }).ToList();

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error listing DirectML devices");
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error: {ex.Message}");
            }
        }

        /// <summary>
        /// Get information about a specific device.
        /// </summary>
        [HttpGet("devices/{deviceId:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<object>> GetDeviceAsync(Guid deviceId)
        {
            try
            {
                var device = await _directMlService.GetDeviceAsync(deviceId);
                if (device == null)
                {
                    _logger.LogWarning("Device {DeviceId} not found", deviceId);
                    return NotFound();
                }

                return Ok(new
                {
                    id = device.Id,
                    index = device.Index,
                    name = device.Name,
                    vendor = device.Vendor,
                    providerType = device.ProviderType.ToString(),
                    memoryMB = device.MemoryMB,
                    deviceType = device.DeviceType,
                    isInitialized = device.IsInitialized,
                    createdAt = device.CreatedAt
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting device {DeviceId}", deviceId);
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error: {ex.Message}");
            }
        }

        /// <summary>
        /// Create a new inference session with custom options.
        /// </summary>
        [HttpPost("sessions")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<object>> CreateSessionAsync(
            [FromQuery] string modelPath,
            [FromQuery] string? provider = null,
            [FromQuery] int deviceId = 0,
            [FromQuery] string? executionMode = null,
            [FromQuery] bool enableCpuMemArena = true,
            [FromQuery] bool enableMemoryPattern = true,
            [FromQuery] int intraOpNumThreads = 0,
            [FromQuery] int interOpNumThreads = 0,
            CancellationToken cancellationToken = default)
        {
            try
            {
                if (string.IsNullOrEmpty(modelPath))
                {
                    return BadRequest("modelPath is required");
                }

                var providerType = Enum.TryParse<ExecutionProviderType>(provider, true, out var pt)
                    ? pt
                    : ExecutionProviderType.DirectML;

                var execMode = Enum.TryParse<ExecutionMode>(executionMode, true, out var em)
                    ? em
                    : ExecutionMode.ORT_SEQUENTIAL;

                var options = new OnnxModelOptions
                {
                    ModelPath = modelPath,
                    PreferredProvider = providerType,
                    DeviceId = deviceId,
                    ExecutionMode = execMode,
                    EnableCpuMemArena = enableCpuMemArena,
                    EnableMemoryPattern = enableMemoryPattern,
                    IntraOpNumThreads = intraOpNumThreads,
                    InterOpNumThreads = interOpNumThreads
                };

                _logger.LogInformation("Creating session for model {ModelPath} on provider {Provider}",
                    modelPath, providerType);

                var session = await _directMlService.CreateSessionAsync(options, cancellationToken);
                if (session == null)
                {
                    _logger.LogError("Failed to create session");
                    return BadRequest("Failed to create session");
                }

                _logger.LogInformation("Created session {SessionId}", session.Id);

                return CreatedAtAction(nameof(GetSessionAsync), new { sessionId = session.Id }, new
                {
                    id = session.Id,
                    deviceId = session.Device.Id,
                    deviceName = session.Device.Name,
                    modelPath = session.ModelPath,
                    providerType = session.Options.PreferredProvider.ToString(),
                    isActive = session.IsActive,
                    inputNames = session.InputNames,
                    outputNames = session.OutputNames,
                    createdAt = session.CreatedAt,
                    lastUsedAt = session.LastUsedAt
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating session");
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error: {ex.Message}");
            }
        }

        /// <summary>
        /// Get information about a specific session.
        /// </summary>
        [HttpGet("sessions/{sessionId:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<object>> GetSessionAsync(Guid sessionId)
        {
            try
            {
                var session = _directMlService.GetSession(sessionId);
                if (session == null)
                {
                    _logger.LogWarning("Session {SessionId} not found", sessionId);
                    return NotFound();
                }

                return Ok(new
                {
                    id = session.Id,
                    deviceId = session.Device.Id,
                    deviceName = session.Device.Name,
                    modelPath = session.ModelPath,
                    providerType = session.Options.PreferredProvider.ToString(),
                    isActive = session.IsActive,
                    inputNames = session.InputNames,
                    outputNames = session.OutputNames,
                    createdAt = session.CreatedAt,
                    lastUsedAt = session.LastUsedAt
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting session {SessionId}", sessionId);
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error: {ex.Message}");
            }
        }

        /// <summary>
        /// List all active sessions.
        /// </summary>
        [HttpGet("sessions")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<ActionResult<List<object>>> GetSessionsAsync()
        {
            try
            {
                var sessions = _directMlService.Sessions.Values.Select(s => (object)new
                {
                    id = s.Id,
                    deviceId = s.Device.Id,
                    deviceName = s.Device.Name,
                    modelPath = s.ModelPath,
                    providerType = s.Options.PreferredProvider.ToString(),
                    isActive = s.IsActive,
                    inputNames = s.InputNames,
                    outputNames = s.OutputNames,
                    createdAt = s.CreatedAt,
                    lastUsedAt = s.LastUsedAt
                }).ToList();

                return Ok(sessions);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error listing sessions");
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error: {ex.Message}");
            }
        }

        /// <summary>
        /// Dispose a specific session.
        /// </summary>
        [HttpDelete("sessions/{sessionId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult> DeleteSessionAsync(Guid sessionId)
        {
            try
            {
                _logger.LogInformation("Disposing session {SessionId}", sessionId);

                var disposed = _directMlService.DisposeSession(sessionId);
                if (!disposed)
                {
                    _logger.LogWarning("Session {SessionId} not found", sessionId);
                    return NotFound();
                }

                _logger.LogInformation("Successfully disposed session {SessionId}", sessionId);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error disposing session {SessionId}", sessionId);
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error: {ex.Message}");
            }
        }

        /// <summary>
        /// Dispose all sessions.
        /// </summary>
        [HttpDelete("sessions")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<ActionResult> DeleteAllSessionsAsync()
        {
            try
            {
                _logger.LogInformation("Disposing all sessions");

                _directMlService.DisposeAllSessions();

                _logger.LogInformation("Successfully disposed all sessions");
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error disposing all sessions");
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error: {ex.Message}");
            }
        }

        /// <summary>
        /// Load a bird song classification model.
        /// </summary>
        [HttpPost("birds-song-model")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<object>> LoadBirdSongModelAsync(
            [FromQuery] string modelPath,
            [FromQuery] string? provider = null,
            CancellationToken cancellationToken = default)
        {
            try
            {
                if (string.IsNullOrEmpty(modelPath))
                {
                    return BadRequest("modelPath is required");
                }

                var providerType = Enum.TryParse<ExecutionProviderType>(provider, true, out var pt)
                    ? pt
                    : ExecutionProviderType.DirectML;

                _logger.LogInformation("Loading bird song model from {ModelPath}", modelPath);

                var session = await _directMlService.LoadBirdSongModelAsync(modelPath, providerType, cancellationToken);
                if (session == null)
                {
                    return BadRequest("Failed to load bird song model");
                }

                return CreatedAtAction(nameof(GetSessionAsync), new { sessionId = session.Id }, new
                {
                    id = session.Id,
                    deviceId = session.Device.Id,
                    deviceName = session.Device.Name,
                    modelPath = session.ModelPath,
                    isActive = session.IsActive
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading bird song model");
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error: {ex.Message}");
            }
        }
    }
}