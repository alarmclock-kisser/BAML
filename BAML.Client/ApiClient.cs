using BAML.Runtime;
using alarmclockkisser.MediaHandling;
using RoFMLogger;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace BAML.Client;

/// <summary>
/// Configuration for the BAML API client.
/// </summary>
public class ApiClientConfiguration
{
    public string ApiBaseUrl { get; set; } = "http://localhost:5145";
    public int LogLevel { get; set; } = 5; // Information
}

/// <summary>
/// High-level API client for BAML using HttpClient directly.
/// </summary>
public class ApiClient
{
    private readonly HttpClient httpClient;
    private readonly IRollingFileMemoryLogger logger;
    private readonly JsonSerializerOptions jsonSerializerOptions = new() 
    { 
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new MediaInfoJsonConverter() }
    };

    private HubConnection? _hubConnection;
    private readonly SemaphoreSlim signalRConnectionLock = new(1, 1);

    public string BaseUrl { get; }
    public LogLevel LogLevel { get; set; } = LogLevel.Information;

    /// <summary>Raised when a log line is received from the API via SignalR.</summary>
    public event Action<DateTime, string>? LogWritten;

    /// <summary>Whether the SignalR log connection is currently established.</summary>
    public bool IsSignalRConnected => this._hubConnection?.State == HubConnectionState.Connected;

    public ApiClient(ApiClientConfiguration configuration, IRollingFileMemoryLogger logger, HttpClient? httpClient = null)
    {
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        this.BaseUrl = configuration.ApiBaseUrl;
        this.httpClient = httpClient ?? new HttpClient();
        this.httpClient.BaseAddress ??= new Uri(this.BaseUrl);
        this.httpClient.Timeout = TimeSpan.FromMinutes(10);
        this.httpClient.MaxResponseContentBufferSize = int.MaxValue;
        this.LogLevel = (LogLevel)configuration.LogLevel;
    }

    /// <summary>
    /// Starts (or restarts) the SignalR log connection to the API hub at /hubs/log.
    /// Safe to call repeatedly; concurrent or already-connected calls are no-ops.
    /// </summary>
    public async Task StartSignalRConnectionAsync(CancellationToken cancellationToken = default)
    {
        await this.signalRConnectionLock.WaitAsync(cancellationToken);
        try
        {
            if (this._hubConnection?.State is HubConnectionState.Connected or HubConnectionState.Connecting or HubConnectionState.Reconnecting)
            {
                return;
            }

            if (this._hubConnection is not null)
            {
                await this._hubConnection.DisposeAsync();
            }

            var hubUrl = $"{this.BaseUrl.TrimEnd('/')}/hubs/log";
            var hubConnection = new HubConnectionBuilder()
                .WithUrl(hubUrl)
                .WithAutomaticReconnect()
                .Build();

            hubConnection.On<DateTime, string>("LogWritten", (timestamp, line) =>
            {
                this.LogWritten?.Invoke(timestamp, line);
            });

            await hubConnection.StartAsync(cancellationToken);
            this._hubConnection = hubConnection;
        }
        finally
        {
            this.signalRConnectionLock.Release();
        }
    }

    /// <summary>Stops and disposes the SignalR log connection.</summary>
    public async Task StopSignalRConnectionAsync()
    {
        await this.signalRConnectionLock.WaitAsync();
        try
        {
            if (this._hubConnection is not null)
            {
                await this._hubConnection.StopAsync();
                await this._hubConnection.DisposeAsync();
                this._hubConnection = null;
            }
        }
        finally
        {
            this.signalRConnectionLock.Release();
        }
    }

    /// <summary>
    /// Gets log lines: local frontend logger lines when <paramref name="frontendLog"/> is true,
    /// otherwise server log lines fetched from the API via /log-lines.
    /// </summary>
    public async Task<string[]> GetLogListAsync(bool frontendLog = false, int nLastMax = 0)
    {
        DateTime started = DateTime.Now;
        int count = 0;
        try
        {
            var frontendLogLines = this.logger.GetLogLines();
            var logLines = frontendLog
                ? frontendLogLines.TakeLast(nLastMax <= 0 ? frontendLogLines.Count : nLastMax)
                : await this.GetServerLogLinesAsync(nLastMax);
            count = logLines.Count();
            return logLines.ToArray();
        }
        catch (Exception ex)
        {
            await this.logger.LogAsync(ex);
            return [];
        }
        finally
        {
            if ((int)this.LogLevel >= 5)
            {
                await this.logger.LogAsync($"[ApiClient] : GetLogListAsync() (elapsed={DateTime.Now - started}, frontend={frontendLog}, count={count})");
            }
        }
    }

    private async Task<List<string>> GetServerLogLinesAsync(int nLastMax)
    {
        try
        {
            var response = await this.httpClient.GetAsync($"/log-lines?nLastMax={nLastMax}");
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<List<string>>(json, this.jsonSerializerOptions) ?? [];
        }
        catch
        {
            return [];
        }
    }

    /// <summary>Clears the in-memory server log via the API.</summary>
    public async Task<bool> ClearServerLogAsync()
    {
        DateTime started = DateTime.Now;
        try
        {
            var response = await this.httpClient.DeleteAsync("/log-clear");
            response.EnsureSuccessStatusCode();
            return true;
        }
        catch (Exception ex)
        {
            await this.logger.LogAsync(ex);
            return false;
        }
        finally
        {
            if ((int)this.LogLevel >= 5)
            {
                await this.logger.LogAsync($"[ApiClient] : ClearServerLogAsync() (elapsed={DateTime.Now - started})");
            }
        }
    }

    // Media endpoints

    public async Task<List<IMediaInfo>?> ListMediaAsync(string? type = null)
    {
        DateTime started = DateTime.Now;
        int count = 0;
        try
        {
            var url = "/Media";
            if (!string.IsNullOrEmpty(type))
                url += $"?type={Uri.EscapeDataString(type)}";

            var response = await this.httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();
            
            var json = await response.Content.ReadAsStringAsync();
            var media = JsonSerializer.Deserialize<List<IMediaInfo>>(json, this.jsonSerializerOptions);
            count = media?.Count ?? 0;
            return media;
        }
        catch (Exception ex)
        {
            await this.logger.LogAsync(ex);
            return null;
        }
        finally
        {
            if ((int)this.LogLevel >= 5)
            {
                await this.logger.LogAsync($"[ApiClient] : ListMediaAsync() (elapsed={DateTime.Now - started}, count={count})");
            }
        }
    }

    public async Task<IMediaInfo?> GetMediaInfoAsync(Guid id)
    {
        DateTime started = DateTime.Now;
        bool hasValue = false;
        try
        {
            var response = await this.httpClient.GetAsync($"/Media/{id}");
            response.EnsureSuccessStatusCode();
            
            var json = await response.Content.ReadAsStringAsync();
            var info = JsonSerializer.Deserialize<IMediaInfo>(json, this.jsonSerializerOptions);
            hasValue = info != null;
            return info;
        }
        catch (Exception ex)
        {
            await this.logger.LogAsync(ex);
            return null;
        }
        finally
        {
            if ((int)this.LogLevel >= 5)
            {
                await this.logger.LogAsync($"[ApiClient] : GetMediaInfoAsync() (elapsed={DateTime.Now - started}), {(hasValue ? "returned DTO" : "returned NULL")}");
            }
        }
    }

    public async Task<IMediaData?> GetMediaDataAsync(Guid id)
    {
        DateTime started = DateTime.Now;
        bool hasValue = false;
        try
        {
            var response = await this.httpClient.GetAsync($"/Media/{id}/data");
            response.EnsureSuccessStatusCode();
            
            var json = await response.Content.ReadAsStringAsync();
            var data = JsonSerializer.Deserialize<IMediaData>(json, this.jsonSerializerOptions);
            hasValue = data != null;
            return data;
        }
        catch (Exception ex)
        {
            await this.logger.LogAsync(ex);
            return null;
        }
        finally
        {
            if ((int)this.LogLevel >= 5)
            {
                await this.logger.LogAsync($"[ApiClient] : GetMediaDataAsync() (elapsed={DateTime.Now - started}), {(hasValue ? "returned DTO" : "returned NULL")}");
            }
        }
    }

    public async Task<IMediaInfo?> UploadMediaAsync(Stream fileStream, string fileName, string contentType = "application/octet-stream")
    {
        DateTime started = DateTime.Now;
        bool hasValue = false;
        try
        {
            // Copy stream to memory first to avoid streaming issues
            var memoryStream = new MemoryStream();
            await fileStream.CopyToAsync(memoryStream);
            memoryStream.Position = 0;

            using var formData = new MultipartFormDataContent();
            var fileContent = new StreamContent(memoryStream);
            fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);
            formData.Add(fileContent, "file", fileName);

            var response = await this.httpClient.PostAsync("/Media/upload", formData);
            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync();
                throw new HttpRequestException($"Upload failed with {(int)response.StatusCode}: {errorBody}");
            }
            
            var json = await response.Content.ReadAsStringAsync();
            var info = JsonSerializer.Deserialize<IMediaInfo>(json, this.jsonSerializerOptions);
            hasValue = info != null;
            return info;
        }
        catch (Exception ex)
        {
            await this.logger.LogAsync(ex);
            return null;
        }
        finally
        {
            if ((int)this.LogLevel >= 5)
            {
                await this.logger.LogAsync($"[ApiClient] : UploadMediaAsync() (elapsed={DateTime.Now - started}), {(hasValue ? "returned DTO" : "returned NULL")}");
            }
        }
    }

    public async Task<bool> DeleteMediaAsync(Guid id)
    {
        DateTime started = DateTime.Now;
        bool value = false;
        try
        {
            var response = await this.httpClient.DeleteAsync($"/Media/{id}");
            response.EnsureSuccessStatusCode();
            value = true;
            return true;
        }
        catch (Exception ex)
        {
            await this.logger.LogAsync(ex);
            return false;
        }
        finally
        {
            if ((int)this.LogLevel >= 5)
            {
                await this.logger.LogAsync($"[ApiClient] : DeleteMediaAsync() (elapsed={DateTime.Now - started}), {(value ? "returned TRUE" : "returned FALSE")}");
            }
        }
    }

    /// <summary>
    /// Gets the waveform image of an audio object as PNG bytes.
    /// </summary>
    public async Task<byte[]?> GetWaveformAsync(
        Guid id,
        int width = 800,
        int height = 300,
        int samplesPerPixel = 1,
        double offsetTime = 0.0,
        bool drawSeparateChannels = false,
        string? graphColor = null,
        string? backColor = null)
    {
        DateTime started = DateTime.Now;
        byte[]? result = null;
        try
        {
            var url = $"/Media/{id}/waveform?width={width}&height={height}&samplesPerPixel={samplesPerPixel}&offsetTime={offsetTime}&drawSeparateChannels={drawSeparateChannels}";
            if (!string.IsNullOrEmpty(graphColor))
                url += $"&graphColor={Uri.EscapeDataString(graphColor)}";
            if (!string.IsNullOrEmpty(backColor))
                url += $"&backColor={Uri.EscapeDataString(backColor)}";

            var response = await this.httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync();
                throw new HttpRequestException($"Waveform request failed with {(int)response.StatusCode}: {errorBody}");
            }

            result = await response.Content.ReadAsByteArrayAsync();
            return result;
        }
        catch (Exception ex)
        {
            await this.logger.LogAsync(ex);
            return null;
        }
        finally
        {
            if ((int)this.LogLevel >= 5)
            {
                await this.logger.LogAsync($"[ApiClient] : GetWaveformAsync() (elapsed={DateTime.Now - started}), {(result != null ? $"returned {result.Length} bytes" : "returned NULL")}");
            }
        }
    }

    // Audio Inference endpoints

    public async Task<AudioInferenceResponse?> RunAudioInferenceAsync(
        Guid audioId,
        Guid? sessionId = null,
        AudioFeatureKind feature = AudioFeatureKind.LogMel,
        int targetSampleRate = 0,
        int numMelBands = 80,
        int numMfccCoefficients = 13,
        int fftSize = 2048,
        int hopLength = 512,
        float floorDb = -80f,
        int channels = 1,
        bool transpose = false,
        int fixedFeatureLength = 0,
        int maxFrames = 0,
        bool mono = true,
        bool normalize = false)
    {
        DateTime started = DateTime.Now;
        bool hasValue = false;
        try
        {
            var request = new AudioInferenceRequest
            {
                AudioId = audioId,
                SessionId = sessionId,
                Feature = feature,
                TargetSampleRate = targetSampleRate,
                NumMelBands = numMelBands,
                NumMfccCoefficients = numMfccCoefficients,
                FftSize = fftSize,
                HopLength = hopLength,
                FloorDb = floorDb,
                Channels = channels,
                Transpose = transpose,
                FixedFeatureLength = fixedFeatureLength,
                MaxFrames = maxFrames,
                Mono = mono,
                Normalize = normalize
            };

            var json = JsonSerializer.Serialize(request, this.jsonSerializerOptions);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
            
            var response = await this.httpClient.PostAsync("/api/AudioInference/run", content);
            response.EnsureSuccessStatusCode();
            
            var responseJson = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<AudioInferenceResponse>(responseJson, this.jsonSerializerOptions);
            hasValue = result != null;
            return result;
        }
        catch (Exception ex)
        {
            await this.logger.LogAsync(ex);
            return null;
        }
        finally
        {
            if ((int)this.LogLevel >= 5)
            {
                await this.logger.LogAsync($"[ApiClient] : RunAudioInferenceAsync() (elapsed={DateTime.Now - started}), {(hasValue ? "returned DTO" : "returned NULL")}");
            }
        }
    }

    public async Task<object?> InspectAudioAsync(
        Guid audioId,
        Guid? sessionId = null,
        AudioFeatureKind feature = AudioFeatureKind.LogMel,
        int targetSampleRate = 0,
        int numMelBands = 80,
        int numMfccCoefficients = 13,
        int fftSize = 2048,
        int hopLength = 512,
        float floorDb = -80f,
        int channels = 1,
        bool transpose = false,
        int fixedFeatureLength = 0,
        int maxFrames = 0,
        bool mono = true,
        bool normalize = false)
    {
        DateTime started = DateTime.Now;
        bool hasValue = false;
        try
        {
            var request = new AudioInferenceRequest
            {
                AudioId = audioId,
                SessionId = sessionId,
                Feature = feature,
                TargetSampleRate = targetSampleRate,
                NumMelBands = numMelBands,
                NumMfccCoefficients = numMfccCoefficients,
                FftSize = fftSize,
                HopLength = hopLength,
                FloorDb = floorDb,
                Channels = channels,
                Transpose = transpose,
                FixedFeatureLength = fixedFeatureLength,
                MaxFrames = maxFrames,
                Mono = mono,
                Normalize = normalize
            };

            var json = JsonSerializer.Serialize(request, this.jsonSerializerOptions);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
            
            var response = await this.httpClient.PostAsync("/api/AudioInference/inspect", content);
            response.EnsureSuccessStatusCode();
            
            var responseJson = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<object>(responseJson, this.jsonSerializerOptions);
            hasValue = result != null;
            return result;
        }
        catch (Exception ex)
        {
            await this.logger.LogAsync(ex);
            return null;
        }
        finally
        {
            if ((int)this.LogLevel >= 5)
            {
                await this.logger.LogAsync($"[ApiClient] : InspectAudioAsync() (elapsed={DateTime.Now - started}), {(hasValue ? "returned DTO" : "returned NULL")}");
            }
        }
    }

    // ONNX Model endpoints

    public async Task<List<OnnxModelRepo>?> ListRepositoriesAsync()
    {
        DateTime started = DateTime.Now;
        int count = 0;
        try
        {
            var response = await this.httpClient.GetAsync("/api/OnnxModel/repositories");
            response.EnsureSuccessStatusCode();
            
            var json = await response.Content.ReadAsStringAsync();
            var repos = JsonSerializer.Deserialize<List<OnnxModelRepo>>(json, this.jsonSerializerOptions);
            count = repos?.Count ?? 0;
            return repos;
        }
        catch (Exception ex)
        {
            await this.logger.LogAsync(ex);
            return null;
        }
        finally
        {
            if ((int)this.LogLevel >= 5)
            {
                await this.logger.LogAsync($"[ApiClient] : ListRepositoriesAsync() (elapsed={DateTime.Now - started}, count={count})");
            }
        }
    }

    public async Task<RepoDetails?> GetRepositoryDetailsAsync(string repoId)
    {
        DateTime started = DateTime.Now;
        bool hasValue = false;
        try
        {
            var response = await this.httpClient.GetAsync($"/api/OnnxModel/repositories/{repoId}");
            response.EnsureSuccessStatusCode();
            
            var json = await response.Content.ReadAsStringAsync();
            var details = JsonSerializer.Deserialize<RepoDetails>(json, this.jsonSerializerOptions);
            hasValue = details != null;
            return details;
        }
        catch (Exception ex)
        {
            await this.logger.LogAsync(ex);
            return null;
        }
        finally
        {
            if ((int)this.LogLevel >= 5)
            {
                await this.logger.LogAsync($"[ApiClient] : GetRepositoryDetailsAsync() (elapsed={DateTime.Now - started}), {(hasValue ? "returned DTO" : "returned NULL")}");
            }
        }
    }

    public async Task<RepoLoadResult?> LoadRepositoryAsync(
        string repoId,
        ExecutionProviderType preferredProvider = ExecutionProviderType.DirectML,
        bool loadTokenizer = true,
        int deviceId = 0)
    {
        DateTime started = DateTime.Now;
        bool hasValue = false;
        try
        {
            var request = new LoadModelRepoRequest
            {
                ModelRepoId = repoId,
                PreferredProvider = preferredProvider,
                LoadTokenizer = loadTokenizer,
                DeviceId = deviceId
            };

            var json = JsonSerializer.Serialize(request, this.jsonSerializerOptions);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
            
            var response = await this.httpClient.PostAsync($"/api/OnnxModel/repositories/{repoId}/load", content);
            response.EnsureSuccessStatusCode();
            
            var responseJson = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<RepoLoadResult>(responseJson, this.jsonSerializerOptions);
            hasValue = result != null;
            return result;
        }
        catch (Exception ex)
        {
            await this.logger.LogAsync(ex);
            return null;
        }
        finally
        {
            if ((int)this.LogLevel >= 5)
            {
                await this.logger.LogAsync($"[ApiClient] : LoadRepositoryAsync() (elapsed={DateTime.Now - started}), {(hasValue ? "returned DTO" : "returned NULL")}");
            }
        }
    }

    public async Task<bool> UnloadRepositoryAsync(string repoId)
    {
        DateTime started = DateTime.Now;
        bool value = false;
        try
        {
            var response = await this.httpClient.PostAsync($"/api/OnnxModel/repositories/{repoId}/unload", null);
            response.EnsureSuccessStatusCode();
            value = true;
            return true;
        }
        catch (Exception ex)
        {
            await this.logger.LogAsync(ex);
            return false;
        }
        finally
        {
            if ((int)this.LogLevel >= 5)
            {
                await this.logger.LogAsync($"[ApiClient] : UnloadRepositoryAsync() (elapsed={DateTime.Now - started}), {(value ? "returned TRUE" : "returned FALSE")}");
            }
        }
    }

    public async Task<List<SessionInfo>?> ListSessionsAsync()
    {
        DateTime started = DateTime.Now;
        int count = 0;
        try
        {
            var response = await this.httpClient.GetAsync("/api/OnnxModel/sessions");
            response.EnsureSuccessStatusCode();
            
            var json = await response.Content.ReadAsStringAsync();
            var sessions = JsonSerializer.Deserialize<List<SessionInfo>>(json, this.jsonSerializerOptions);
            count = sessions?.Count ?? 0;
            return sessions;
        }
        catch (Exception ex)
        {
            await this.logger.LogAsync(ex);
            return null;
        }
        finally
        {
            if ((int)this.LogLevel >= 5)
            {
                await this.logger.LogAsync($"[ApiClient] : ListSessionsAsync() (elapsed={DateTime.Now - started}, count={count})");
            }
        }
    }

    // DirectML endpoints

    public async Task<bool> InitializeDirectMlAsync()
    {
        DateTime started = DateTime.Now;
        bool value = false;
        try
        {
            var response = await this.httpClient.PostAsync("/api/DirectMl/initialize", null);
            response.EnsureSuccessStatusCode();
            value = true;
            return true;
        }
        catch (Exception ex)
        {
            await this.logger.LogAsync(ex);
            return false;
        }
        finally
        {
            if ((int)this.LogLevel >= 5)
            {
                await this.logger.LogAsync($"[ApiClient] : InitializeDirectMlAsync() (elapsed={DateTime.Now - started}), {(value ? "returned TRUE" : "returned FALSE")}");
            }
        }
    }

    public async Task<List<OnnxDeviceInfo>?> GetDevicesAsync()
    {
        DateTime started = DateTime.Now;
        int count = 0;
        try
        {
            var response = await this.httpClient.GetAsync("/api/DirectMl/devices");
            response.EnsureSuccessStatusCode();
            
            var json = await response.Content.ReadAsStringAsync();
            
            // Configure JSON options to handle enum as string
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
            };
            
            var devices = JsonSerializer.Deserialize<List<OnnxDeviceInfo>>(json, options);
            count = devices?.Count ?? 0;
            return devices;
        }
        catch (Exception ex)
        {
            await this.logger.LogAsync(ex);
            return null;
        }
        finally
        {
            if ((int)this.LogLevel >= 5)
            {
                await this.logger.LogAsync($"[ApiClient] : GetDevicesAsync() (elapsed={DateTime.Now - started}, count={count})");
            }
        }
    }

    public async Task<bool> DeleteAllSessionsAsync()
    {
        DateTime started = DateTime.Now;
        bool value = false;
        try
        {
            var response = await this.httpClient.DeleteAsync("/api/DirectMl/sessions");
            response.EnsureSuccessStatusCode();
            value = true;
            return true;
        }
        catch (Exception ex)
        {
            await this.logger.LogAsync(ex);
            return false;
        }
        finally
        {
            if ((int)this.LogLevel >= 5)
            {
                await this.logger.LogAsync($"[ApiClient] : DeleteAllSessionsAsync() (elapsed={DateTime.Now - started}), {(value ? "returned TRUE" : "returned FALSE")}");
            }
        }
    }
}