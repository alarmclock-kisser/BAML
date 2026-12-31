using Microsoft.ML.OnnxRuntime;
using RoFMLogger;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace BAML.Runtime
{

    /// <summary>
    /// ONNX Runtime execution provider types.
    /// </summary>
    public enum ExecutionProviderType
    {
        /// <summary>CPU-only inference.</summary>
        CPU,
        /// <summary>NVIDIA CUDA GPU acceleration.</summary>
        CUDA,
        /// <summary>DirectML (Windows DirectX 12) for AMD/Intel/NVIDIA GPUs.</summary>
        DirectML,
        /// <summary>TensorRT optimization (NVIDIA).</summary>
        TensorRT
    }

    /// <summary>
    /// Information about a detected ONNX execution provider device.
    /// </summary>
    public sealed class OnnxDeviceInfo
    {
        /// <summary>Unique device identifier.</summary>
        public Guid Id { get; init; } = Guid.NewGuid();

        /// <summary>Device index (0-based).</summary>
        public int Index { get; init; }

        /// <summary>Device name.</summary>
        public string Name { get; init; } = string.Empty;

        /// <summary>Vendor name (NVIDIA, AMD, Intel, Microsoft).</summary>
        public string Vendor { get; init; } = string.Empty;

        /// <summary>Execution provider type.</summary>
        public ExecutionProviderType ProviderType { get; init; }

        /// <summary>Available device memory in MB (if detectable).</summary>
        public long? MemoryMB { get; init; }

        /// <summary>Device type: "GPU", "CPU" or "Accelerator".</summary>
        public string DeviceType { get; init; } = string.Empty;

        /// <summary>Whether this device is currently initialized and ready.</summary>
        public bool IsInitialized { get; set; }

        /// <summary>Device creation timestamp (UTC).</summary>
        public DateTime CreatedAt { get; init; } = DateTime.UtcNow;

        /// <summary>Additional device properties (vendor id, device id, metadata entries, ...).</summary>
        public Dictionary<string, object> Properties { get; init; } = [];
    }

    /// <summary>
    /// Options for loading an ONNX model.
    /// </summary>
    public sealed class OnnxModelOptions
    {
        /// <summary>Path to the ONNX model file (.onnx).</summary>
        public string? ModelPath { get; init; }

        /// <summary>Execution provider preference (default: CPU).</summary>
        public ExecutionProviderType PreferredProvider { get; init; } = ExecutionProviderType.CPU;

        /// <summary>Execution mode (sequential or parallel).</summary>
        public ExecutionMode ExecutionMode { get; init; } = ExecutionMode.ORT_SEQUENTIAL;

        /// <summary>Graph optimization level.</summary>
        public GraphOptimizationLevel OptimizationLevel { get; init; } = GraphOptimizationLevel.ORT_ENABLE_ALL;

        /// <summary>Enable CPU memory arena (reduces allocations).</summary>
        public bool EnableCpuMemArena { get; init; } = true;

        /// <summary>Enable memory pattern (optimizes memory usage).</summary>
        public bool EnableMemoryPattern { get; init; } = true;

        /// <summary>Number of intra-op threads (0 = ORT default/auto).</summary>
        public int IntraOpNumThreads { get; init; } = 0;

        /// <summary>Number of inter-op threads (0 = ORT default/auto).</summary>
        public int InterOpNumThreads { get; init; } = 0;

        /// <summary>GPU device id (for CUDA/DirectML/TensorRT selection).</summary>
        public int DeviceId { get; init; } = 0;

        /// <summary>Execution-provider options passed to the native provider (device_id, cudnn_conv_algo_search, ...).</summary>
        public Dictionary<string, string> ProviderOptions { get; init; } = [];
    }

    /// <summary>
    /// Represents an inference session with a loaded ONNX model.
    /// </summary>
    public sealed class OnnxInferenceSession : IDisposable
    {
        private readonly RollingFileMemoryLogger _logger;
        private InferenceSession? _session;
        private bool _disposed;

        /// <summary>Unique session identifier.</summary>
        public Guid Id { get; init; } = Guid.NewGuid();

        /// <summary>Device this session is bound to.</summary>
        public OnnxDeviceInfo Device { get; init; } = null!;

        /// <summary>Model options used for this session.</summary>
        public OnnxModelOptions Options { get; init; } = null!;

        /// <summary>Model path (if loaded from file).</summary>
        public string? ModelPath => Options.ModelPath;

        /// <summary>Whether the session is active and ready.</summary>
        public bool IsActive => !_disposed && _session != null;

        /// <summary>Session creation timestamp (UTC).</summary>
        public DateTime CreatedAt { get; init; } = DateTime.UtcNow;

        /// <summary>Last used timestamp (UTC).</summary>
        public DateTime LastUsedAt { get; private set; } = DateTime.UtcNow;

        /// <summary>Model input names.</summary>
        public IReadOnlyList<string> InputNames =>
            _session?.InputNames.ToList() ?? (IReadOnlyList<string>)[];

        /// <summary>Model output names.</summary>
        public IReadOnlyList<string> OutputNames =>
            _session?.OutputNames.ToList() ?? (IReadOnlyList<string>)[];

        internal OnnxInferenceSession(OnnxDeviceInfo device, OnnxModelOptions options, RollingFileMemoryLogger logger)
        {
            Device = device ?? throw new ArgumentNullException(nameof(device));
            Options = options ?? throw new ArgumentNullException(nameof(options));
            _logger = logger ?? new RollingFileMemoryLogger();
        }

        /// <summary>
        /// Loads the ONNX model from the configured path.
        /// </summary>
        public Task<bool> LoadModelAsync(CancellationToken cancellationToken = default)
        {
            return Task.Run<bool>(() =>
            {
                if (_disposed)
                {
                    throw new ObjectDisposedException(nameof(OnnxInferenceSession));
                }

                if (string.IsNullOrEmpty(Options.ModelPath) || !File.Exists(Options.ModelPath))
                {
                    _logger.LogError($"Model file not found: {Options.ModelPath}");
                    return false;
                }

                try
                {
                    _logger.LogInfo($"Loading ONNX model {Options.ModelPath} on provider {Options.PreferredProvider}");

                    var sessionOptions = new SessionOptions
                    {
                        ExecutionMode = Options.ExecutionMode,
                        GraphOptimizationLevel = Options.OptimizationLevel,
                        EnableMemoryPattern = Options.EnableMemoryPattern,
                        EnableCpuMemArena = Options.EnableCpuMemArena
                    };

                    if (Options.IntraOpNumThreads > 0)
                    {
                        sessionOptions.IntraOpNumThreads = Options.IntraOpNumThreads;
                    }

                    if (Options.InterOpNumThreads > 0)
                    {
                        sessionOptions.InterOpNumThreads = Options.InterOpNumThreads;
                    }

                    switch (Options.PreferredProvider)
                    {
                        case ExecutionProviderType.CUDA:
                            _logger.LogInfo($"Appending CUDA execution provider (device id {Options.DeviceId})");
                            sessionOptions.AppendExecutionProvider_CUDA(Options.DeviceId);
                            break;

                        case ExecutionProviderType.DirectML:
                            _logger.LogInfo($"Appending DirectML execution provider (device id {Options.DeviceId})");
                            sessionOptions.AppendExecutionProvider_DML(Options.DeviceId);
                            break;

                        case ExecutionProviderType.TensorRT:
                            _logger.LogInfo($"Appending TensorRT execution provider (device id {Options.DeviceId})");
                            sessionOptions.AppendExecutionProvider_Tensorrt(Options.DeviceId);
                            break;

                        default:
                            _logger.LogInfo("Using CPU execution provider");
                            break;
                    }

                    // Apply additional native provider options (e.g. cudnn_conv_algo_search, device_id).
                    if (Options.ProviderOptions.Count > 0)
                    {
                        var epName = Options.PreferredProvider switch
                        {
                            ExecutionProviderType.CUDA => "CUDA",
                            ExecutionProviderType.DirectML => "DML",
                            ExecutionProviderType.TensorRT => "Tensorrt",
                            _ => null
                        };

                        if (epName != null)
                        {
                            var dict = new Dictionary<string, string>(Options.ProviderOptions);
                            sessionOptions.AppendExecutionProvider(epName, dict);
                        }
                    }

                    cancellationToken.ThrowIfCancellationRequested();

                    _session = new InferenceSession(Options.ModelPath, sessionOptions);
                    LastUsedAt = DateTime.UtcNow;

                    Device.IsInitialized = true;

                    _logger.LogInfo($"Model loaded. Inputs: [{string.Join(", ", InputNames)}], Outputs: [{string.Join(", ", OutputNames)}]");
                    return true;
                }
                catch (Exception ex)
                {
                    _logger.LogError($"Failed to load model from {Options.ModelPath}: {ex.Message}");
                    return false;
                }
            }, cancellationToken);
        }

        /// <summary>
        /// Runs inference with a dictionary of named OrtValue inputs.
        /// The returned OrtValues are owned by the caller and must be disposed.
        /// </summary>
        public Task<Dictionary<string, OrtValue>> RunAsync(
            IDictionary<string, OrtValue> inputs,
            CancellationToken cancellationToken = default)
        {
            return Task.Run<Dictionary<string, OrtValue>>(() =>
            {
                if (_disposed)
                {
                    throw new ObjectDisposedException(nameof(OnnxInferenceSession));
                }

                if (_session == null)
                {
                    throw new InvalidOperationException("No model loaded in this session");
                }

                try
                {
                    LastUsedAt = DateTime.UtcNow;

                    var inputDict = new Dictionary<string, OrtValue>(inputs);
                    var outputNames = _session.OutputNames.ToList();

                    var results = _session.Run(new RunOptions(), inputDict, outputNames);

                    var dict = new Dictionary<string, OrtValue>();
                    for (int i = 0; i < outputNames.Count && i < results.Count; i++)
                    {
                        dict[outputNames[i]] = results[i];
                    }

                    return dict;
                }
                catch (Exception ex)
                {
                    _logger.LogError($"Inference failed on device {Device.Name}: {ex.Message}");
                    throw;
                }
            }, cancellationToken);
        }

        /// <summary>
        /// Runs inference with a float array input (convenience method).
        /// </summary>
        public Task<Dictionary<string, OrtValue>> RunAsync(
            string inputName,
            float[] inputData,
            long[] inputShape,
            CancellationToken cancellationToken = default)
        {
            var tensor = OrtValue.CreateTensorValueFromMemory(inputData, inputShape);
            var inputs = new Dictionary<string, OrtValue> { [inputName] = tensor };

            return RunAsync(inputs, cancellationToken);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _session?.Dispose();
            _session = null;
            _disposed = true;

            Device.IsInitialized = false;

            _logger.LogInfo($"Disposed inference session {Id}");
        }
    }

    /// <summary>
    /// Service for managing ONNX Runtime execution providers, devices, and inference sessions.
    /// </summary>
    public sealed class DirectMlService : IDisposable
    {
        private readonly RollingFileMemoryLogger _logger;
        private readonly List<OnnxDeviceInfo> _devices;
        private readonly Dictionary<Guid, OnnxInferenceSession> _sessions;
        private readonly OnnxModelStore _modelStore;
        private readonly SemaphoreSlim _initLock = new(1, 1);
        private OrtEnv? _env;
        private bool _disposed;
        private bool _initialized;

        /// <summary>All detected devices.</summary>
        public IReadOnlyList<OnnxDeviceInfo> Devices => _devices.AsReadOnly();

        /// <summary>Active inference sessions.</summary>
        public IReadOnlyDictionary<Guid, OnnxInferenceSession> Sessions => _sessions.AsReadOnly();

        /// <summary>ONNX model repositories.</summary>
        public IReadOnlyList<OnnxModelRepo> ModelRepositories => this._modelStore.ModelRepositories.AsReadOnly();

        /// <summary>Whether the service is initialized.</summary>
        public bool IsInitialized => _initialized;

        public DirectMlService(RollingFileMemoryLogger? logger = null, string? onnxModelsDirectory = null)
        {
            _logger = logger ?? new RollingFileMemoryLogger();
            _devices = [];
            _sessions = [];
            // Use an externally provided store when available; otherwise create one.
            // This allows TokenizerService and DirectMlService to share the same instance via DI.
            _modelStore = new OnnxModelStore(_logger, onnxModelsDirectory);
        }

        /// <summary>
        /// Creates the service with an externally provided model store (for DI sharing).
        /// </summary>
        public DirectMlService(OnnxModelStore modelStore, RollingFileMemoryLogger? logger = null)
        {
            ArgumentNullException.ThrowIfNull(modelStore);
            _logger = logger ?? new RollingFileMemoryLogger();
            _devices = [];
            _sessions = [];
            _modelStore = modelStore;
        }

        /// <summary>
        /// Ensures the service is initialized (lazy, thread-safe). Called automatically
        /// before any device or session access – no manual initialization required.
        /// </summary>
        private async Task EnsureInitializedAsync(CancellationToken cancellationToken = default)
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(DirectMlService));
            }

            if (_initialized)
            {
                return;
            }

            await _initLock.WaitAsync(cancellationToken);
            try
            {
                if (_initialized)
                {
                    return;
                }

                _logger.LogInfo("Initializing DirectMlService...");

                await Task.Run(DetectDevices, cancellationToken);

                _initialized = true;
                _logger.LogInfo($"DirectMlService initialized with {_devices.Count} device(s)");
            }
            finally
            {
                _initLock.Release();
            }
        }

        /// <summary>
        /// Initializes the service and detects available ONNX execution provider devices.
        /// Optional – the service initializes itself lazily on first access.
        /// </summary>
        public async Task<bool> InitializeAsync(CancellationToken cancellationToken = default)
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(DirectMlService));
            }

            try
            {
                await EnsureInitializedAsync(cancellationToken);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to initialize DirectMlService: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Detects available ONNX execution provider devices via OrtEnv:
        /// GetHardwareDevices() for the concrete devices (CPU/GPU with vendor info),
        /// GetAvailableProviders() for compiled-in EPs (CUDA/TensorRT/DML), and
        /// metadata for memory size.
        /// </summary>
        private void DetectDevices()
        {
            _devices.Clear();

            _env = OrtEnv.Instance();

            // 1) Concrete hardware devices (CPU + GPU with vendor/type info).
            var gpuHardware = new List<OrtHardwareDevice>();
            try
            {
                var hardwareDevices = _env.GetHardwareDevices();
                foreach (var hw in hardwareDevices)
                {
                    var isCpu = hw.Type.ToString().Contains("CPU", StringComparison.OrdinalIgnoreCase);
                    
                    if (!isCpu)
                    {
                        gpuHardware.Add(hw);
                    }

                    var deviceInfo = new OnnxDeviceInfo
                    {
                        Index = _devices.Count,
                        Name = isCpu
                            ? $"CPU ({hw.Vendor})"
                            : $"{hw.Type} ({hw.Vendor})",
                        Vendor = hw.Vendor ?? "Unknown",
                        ProviderType = isCpu ? ExecutionProviderType.CPU : ExecutionProviderType.DirectML,
                        DeviceType = isCpu ? "CPU" : "GPU",
                        MemoryMB = TryReadMemoryMB(hw.Metadata)
                    };

                    deviceInfo.Properties["hardware_type"] = hw.Type.ToString();
                    deviceInfo.Properties["vendor_id"] = hw.VendorId.ToString();
                    deviceInfo.Properties["device_id"] = hw.DeviceId.ToString();
                    deviceInfo.Properties["source"] = "OrtEnv.GetHardwareDevices";

                    _devices.Add(deviceInfo);
                    _logger.LogInfo($"Detected hardware device: {deviceInfo.Name} ({deviceInfo.ProviderType}, {deviceInfo.MemoryMB} MB)");
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"ORT hardware enumeration failed: {ex.Message}");
            }

            // 2) Available execution providers from the native library.
            //    This shows what's compiled into onnxruntime.dll (CUDA, TensorRT, DML).
            try
            {
                var providers = _env.GetAvailableProviders();
                foreach (var epName in providers)
                {
                    var providerType = MapProviderType(epName);
                    if (providerType == ExecutionProviderType.CPU)
                    {
                        continue; // CPU handled in step 1.
                    }

                    // For CUDA/TensorRT: associate with the first matching NVIDIA GPU.
                    // For DML: associate with the first GPU (integrated or discrete).
                    var matchedGpu = gpuHardware.FirstOrDefault(gpu =>
                    {
                        var vendor = gpu.Vendor ?? "";
                        if (providerType == ExecutionProviderType.CUDA || 
                            providerType == ExecutionProviderType.TensorRT)
                        {
                            return vendor.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase);
                        }
                        return true; // DML works with any GPU
                    }) ?? gpuHardware.FirstOrDefault();

                    var deviceInfo = new OnnxDeviceInfo
                    {
                        Index = _devices.Count,
                        Name = $"{epName} Device ({matchedGpu?.Vendor ?? epName})",
                        Vendor = matchedGpu?.Vendor ?? epName,
                        ProviderType = providerType,
                        DeviceType = "GPU",
                        MemoryMB = TryReadMemoryMB(matchedGpu?.Metadata)
                    };

                    if (matchedGpu != null)
                    {
                        deviceInfo.Properties["hardware_type"] = matchedGpu.Type.ToString();
                        deviceInfo.Properties["vendor_id"] = matchedGpu.VendorId.ToString();
                        deviceInfo.Properties["device_id"] = matchedGpu.DeviceId.ToString();
                    }

                    deviceInfo.Properties["ep_name"] = epName;
                    deviceInfo.Properties["source"] = "OrtEnv.GetAvailableProviders";

                    _devices.Add(deviceInfo);
                    _logger.LogInfo($"Detected execution provider: {deviceInfo.Name} ({providerType}, {deviceInfo.MemoryMB} MB)");
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"ORT provider enumeration failed: {ex.Message}");
            }

            _logger.LogInfo($"Total devices detected: {_devices.Count}");
        }

        /// <summary>
        /// Best-effort read of the device memory size from key/value metadata
        /// (e.g. "memory.limit_in_bytes", "device_memory_limit", "vendor_memory_GB").
        /// Logs all metadata keys for debugging.
        /// </summary>
        private long? TryReadMemoryMB(OrtKeyValuePairs? metadata)
        {
            if (metadata == null)
            {
                return null;
            }

            try
            {
                // Try to enumerate entries via reflection since the API is not fully documented.
                var entriesProp = metadata.GetType().GetProperty("Entries");
                if (entriesProp == null)
                {
                    return null;
                }

                var entries = entriesProp.GetValue(metadata);
                if (entries == null)
                {
                    return null;
                }

                // Check if it's enumerable.
                if (entries is not System.Collections.IEnumerable enumerable)
                {
                    return null;
                }

                foreach (var entry in enumerable)
                {
                    // Each entry should be a KeyValuePair<string, string>.
                    var entryType = entry.GetType();
                    var keyProp = entryType.GetProperty("Key");
                    var valueProp = entryType.GetProperty("Value");

                    if (keyProp == null || valueProp == null)
                    {
                        continue;
                    }

                    var key = keyProp.GetValue(entry)?.ToString() ?? string.Empty;
                    var value = valueProp.GetValue(entry)?.ToString() ?? string.Empty;

                    _logger.LogInfo($"[TryReadMemoryMB] Metadata key: '{key}' = '{value}'");

                    // Check if this key might contain memory info.
                    bool isMemoryKey = key.Contains("memory", StringComparison.OrdinalIgnoreCase) ||
                                       key.Contains("mem_size", StringComparison.OrdinalIgnoreCase) ||
                                       key.Contains("vram", StringComparison.OrdinalIgnoreCase) ||
                                       key.Contains("video", StringComparison.OrdinalIgnoreCase) ||
                                       key.Contains("gb", StringComparison.OrdinalIgnoreCase);

                    if (isMemoryKey)
                    {
                        // Try to parse as plain number first (e.g., "1073741824" for bytes).
                        if (long.TryParse(value, out var plainValue) && plainValue > 0)
                        {
                            _logger.LogInfo($"[TryReadMemoryMB] Matched key '{key}' with plain number '{value}' ({plainValue})");

                            // If key contains "gb" and value is small (< 1000), assume GB.
                            if (key.Contains("gb", StringComparison.OrdinalIgnoreCase) && plainValue < 1000)
                            {
                                _logger.LogInfo($"[TryReadMemoryMB] Interpreting as GB: {plainValue} GB = {plainValue * 1024} MB");
                                return plainValue * 1024;
                            }

                            // Otherwise assume bytes and convert to MB.
                            _logger.LogInfo($"[TryReadMemoryMB] Interpreting as bytes: {plainValue} bytes = {plainValue / (1024 * 1024)} MB");
                            return plainValue / (1024 * 1024);
                        }

                        // Try to extract number from strings like "128 MB" or "6023 MB".
                        var match = System.Text.RegularExpressions.Regex.Match(value, @"\d+");
                        if (match.Success && long.TryParse(match.Value, out var extractedValue) && extractedValue > 0)
                        {
                            _logger.LogInfo($"[TryReadMemoryMB] Matched key '{key}' with extracted number '{extractedValue}' from '{value}'");

                            // If value contains "GB", convert to MB.
                            if (value.Contains("GB", StringComparison.OrdinalIgnoreCase))
                            {
                                _logger.LogInfo($"[TryReadMemoryMB] Interpreting as GB: {extractedValue} GB = {extractedValue * 1024} MB");
                                return extractedValue * 1024;
                            }

                            // Otherwise assume already in MB (e.g., "128 MB", "6023 MB").
                            _logger.LogInfo($"[TryReadMemoryMB] Interpreting as MB: {extractedValue} MB");
                            return extractedValue;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Failed to read metadata: {ex.Message}");
            }

            return null;
        }

        private static ExecutionProviderType MapProviderType(string epName)
        {
            // Handle both "CUDA" and "CUDAExecutionProvider" formats.
            var upperName = epName.ToUpperInvariant();

            if (upperName.Contains("CUDA"))
                return ExecutionProviderType.CUDA;

            if (upperName.Contains("DML") || upperName.Contains("DIRECTML"))
                return ExecutionProviderType.DirectML;

            if (upperName.Contains("TENSORRT"))
                return ExecutionProviderType.TensorRT;

            return ExecutionProviderType.CPU;
        }

        /// <summary>Gets all detected devices (initializes the service lazily on first access).</summary>
        public async Task<IReadOnlyList<OnnxDeviceInfo>> GetDevicesAsync(CancellationToken cancellationToken = default)
        {
            await EnsureInitializedAsync(cancellationToken);
            return Devices;
        }

        /// <summary>Gets a device by ID.</summary>
        public async Task<OnnxDeviceInfo?> GetDeviceAsync(Guid deviceId, CancellationToken cancellationToken = default)
        {
            await EnsureInitializedAsync(cancellationToken);
            return GetDevice(deviceId);
        }

        /// <summary>Gets a device by ID (synchronous; assumes the service is already initialized).</summary>
        public OnnxDeviceInfo? GetDevice(Guid deviceId) => _devices.FirstOrDefault(d => d.Id == deviceId);

        /// <summary>Gets a device by index.</summary>
        public async Task<OnnxDeviceInfo?> GetDeviceByIndexAsync(int index, CancellationToken cancellationToken = default)
        {
            await EnsureInitializedAsync(cancellationToken);
            return GetDeviceByIndex(index);
        }

        /// <summary>Gets a device by index (synchronous; assumes the service is already initialized).</summary>
        public OnnxDeviceInfo? GetDeviceByIndex(int index) => _devices.FirstOrDefault(d => d.Index == index);

        /// <summary>Gets a device by execution provider type.</summary>
        public async Task<OnnxDeviceInfo?> GetDeviceByProviderAsync(ExecutionProviderType providerType, CancellationToken cancellationToken = default)
        {
            await EnsureInitializedAsync(cancellationToken);
            return GetDeviceByProvider(providerType);
        }

        /// <summary>Gets a device by execution provider type (synchronous; assumes the service is already initialized).</summary>
        public OnnxDeviceInfo? GetDeviceByProvider(ExecutionProviderType providerType) =>
            _devices.FirstOrDefault(d => d.ProviderType == providerType);

        /// <summary>
        /// Creates a new inference session for the specified device.
        /// Initializes the service lazily on first access.
        /// </summary>
        public async Task<OnnxInferenceSession?> CreateSessionAsync(
            OnnxModelOptions options,
            CancellationToken cancellationToken = default)
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(DirectMlService));
            }

            await EnsureInitializedAsync(cancellationToken);

            var device = GetDeviceByProvider(options.PreferredProvider) ?? GetDeviceByIndex(options.DeviceId);
            if (device == null)
            {
                _logger.LogWarning($"Device not found for provider {options.PreferredProvider}");
                return null;
            }

            try
            {
                var session = new OnnxInferenceSession(device, options, _logger);

                var loaded = await session.LoadModelAsync(cancellationToken);
                if (!loaded)
                {
                    session.Dispose();
                    return null;
                }

                _sessions[session.Id] = session;
                _logger.LogInfo($"Created inference session {session.Id} on device {device.Name}");

                return session;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to create session for device {device.Id}: {ex.Message}");
                return null;
            }
        }

        /// <summary>Gets an existing session by ID.</summary>
        public OnnxInferenceSession? GetSession(Guid sessionId) =>
            _sessions.TryGetValue(sessionId, out var session) ? session : null;

        /// <summary>Disposes a session and removes it from the service.</summary>
        public bool DisposeSession(Guid sessionId)
        {
            if (_sessions.TryGetValue(sessionId, out var session))
            {
                session.Dispose();
                _sessions.Remove(sessionId);
                _logger.LogInfo($"Disposed session {sessionId}");
                return true;
            }
            return false;
        }

        /// <summary>Disposes all sessions.</summary>
        public void DisposeAllSessions()
        {
            foreach (var session in _sessions.Values.ToList())
            {
                session.Dispose();
            }

            _sessions.Clear();
            _logger.LogInfo("Disposed all sessions");
        }

        /// <summary>
        /// Loads a bird song classification model for audio fingerprinting.
        /// </summary>
        public async Task<OnnxInferenceSession?> LoadBirdSongModelAsync(
            string modelPath,
            ExecutionProviderType provider = ExecutionProviderType.DirectML,
            CancellationToken cancellationToken = default)
        {
            var options = new OnnxModelOptions
            {
                ModelPath = modelPath,
                PreferredProvider = provider,
                ExecutionMode = ExecutionMode.ORT_SEQUENTIAL,
                OptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL
            };

            return await CreateSessionAsync(options, cancellationToken);
        }

        /// <summary>
        /// Extracts audio features from raw samples (placeholder for mel-spectrogram, MFCC, etc.).
        /// </summary>
        public float[] ExtractAudioFeatures(float[] audioSamples, int sampleRate = 16000)
        {
            // TODO: Implement feature extraction (mel-spectrogram, MFCC, etc.)
            // This is a placeholder that returns the raw samples normalized.
            if (audioSamples.Length == 0)
            {
                return [];
            }

            var max = audioSamples.Max(Math.Abs);
            if (max == 0)
            {
                return audioSamples;
            }

            return audioSamples.Select(s => s / max).ToArray();
        }

        /// <summary>
        /// Runs bird song inference on extracted features.
        /// </summary>
        public async Task<Dictionary<string, OrtValue>> InferBirdSongAsync(
            OnnxInferenceSession session,
            float[] audioFeatures,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(session.InputNames.FirstOrDefault()))
            {
                throw new InvalidOperationException("Session has no input names");
            }

            var inputName = session.InputNames[0];
            var shape = new long[] { 1, audioFeatures.Length }; // Batch size 1, sequence length

            return await session.RunAsync(inputName, audioFeatures, shape, cancellationToken);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            DisposeAllSessions();
            _disposed = true;

            _logger.LogInfo("Disposed DirectMlService");
        }
    }
}