using BAML.Client;
using BAML.Runtime;
using alarmclockkisser.MediaHandling;

namespace BAML.WebApp.Services;

public class ApiClientService : IApiClientService
{
    private readonly ApiClient _apiClient;

    public ApiClientService(ApiClient apiClient)
    {
        _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
    }

    // Media
    public Task<List<IMediaInfo>?> ListMediaAsync(string? type = null) => 
        _apiClient.ListMediaAsync(type);

    public Task<IMediaInfo?> GetMediaInfoAsync(Guid id) => 
        _apiClient.GetMediaInfoAsync(id);

    public Task<IMediaData?> GetMediaDataAsync(Guid id) => 
        _apiClient.GetMediaDataAsync(id);

    public Task<IMediaInfo?> UploadMediaAsync(Stream fileStream, string fileName, string contentType = "application/octet-stream") => 
        _apiClient.UploadMediaAsync(fileStream, fileName, contentType);

    public Task<bool> DeleteMediaAsync(Guid id) => 
        _apiClient.DeleteMediaAsync(id);

    public Task<byte[]?> GetWaveformAsync(
        Guid id,
        int width = 1200,
        int height = 400,
        int samplesPerPixel = 1,
        double offsetTime = 0.0,
        bool drawSeparateChannels = false,
        string? graphColor = null,
        string? backColor = null) => 
        _apiClient.GetWaveformAsync(id, width, height, samplesPerPixel, offsetTime, drawSeparateChannels, graphColor, backColor);

    // Audio Inference
    public Task<AudioInferenceResponse?> RunAudioInferenceAsync(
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
        bool normalize = false) => 
        _apiClient.RunAudioInferenceAsync(
            audioId, sessionId, feature, targetSampleRate, numMelBands,
            numMfccCoefficients, fftSize, hopLength, floorDb,
            channels, transpose, fixedFeatureLength, maxFrames, mono, normalize);

    // ONNX Model
    public Task<List<OnnxModelRepo>?> ListRepositoriesAsync() => 
        _apiClient.ListRepositoriesAsync();

    public Task<RepoDetails?> GetRepositoryDetailsAsync(string repoId) => 
        _apiClient.GetRepositoryDetailsAsync(repoId);

    public Task<RepoLoadResult?> LoadRepositoryAsync(
        string repoId,
        ExecutionProviderType preferredProvider = ExecutionProviderType.DirectML,
        bool loadTokenizer = true,
        int deviceId = 0) => 
        _apiClient.LoadRepositoryAsync(repoId, preferredProvider, loadTokenizer, deviceId);

    public Task<bool> UnloadRepositoryAsync(string repoId) => 
        _apiClient.UnloadRepositoryAsync(repoId);

    public Task<List<SessionInfo>?> ListSessionsAsync() => 
        _apiClient.ListSessionsAsync();

    // DirectML
    public Task<bool> InitializeDirectMlAsync() => 
        _apiClient.InitializeDirectMlAsync();

    public Task<List<OnnxDeviceInfo>?> GetDevicesAsync() => 
        _apiClient.GetDevicesAsync();

    public Task<bool> DeleteAllSessionsAsync() => 
        _apiClient.DeleteAllSessionsAsync();
}