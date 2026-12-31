using BAML.Client;
using BAML.Runtime;
using alarmclockkisser.MediaHandling;

namespace BAML.WebApp.Services;

public interface IApiClientService
{
    // Media
    Task<List<IMediaInfo>?> ListMediaAsync(string? type = null);
    Task<IMediaInfo?> GetMediaInfoAsync(Guid id);
    Task<IMediaData?> GetMediaDataAsync(Guid id);
    Task<IMediaInfo?> UploadMediaAsync(Stream fileStream, string fileName, string contentType = "application/octet-stream");
    Task<bool> DeleteMediaAsync(Guid id);
    Task<byte[]?> GetWaveformAsync(
        Guid id,
        int width = 1200,
        int height = 400,
        int samplesPerPixel = 1,
        double offsetTime = 0.0,
        bool drawSeparateChannels = false,
        string? graphColor = null,
        string? backColor = null);

    // Audio Inference
    Task<AudioInferenceResponse?> RunAudioInferenceAsync(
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
        bool normalize = false);

    // ONNX Model
    Task<List<OnnxModelRepo>?> ListRepositoriesAsync();
    Task<RepoDetails?> GetRepositoryDetailsAsync(string repoId);
    Task<RepoLoadResult?> LoadRepositoryAsync(
        string repoId,
        ExecutionProviderType preferredProvider = ExecutionProviderType.DirectML,
        bool loadTokenizer = true,
        int deviceId = 0);
    Task<bool> UnloadRepositoryAsync(string repoId);
    Task<List<SessionInfo>?> ListSessionsAsync();

    // DirectML
    Task<bool> InitializeDirectMlAsync();
    Task<List<OnnxDeviceInfo>?> GetDevicesAsync();
    Task<bool> DeleteAllSessionsAsync();
}