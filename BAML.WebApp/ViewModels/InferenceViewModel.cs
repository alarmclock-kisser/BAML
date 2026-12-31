using BAML.Client;
using BAML.Runtime;
using BAML.WebApp.Services;
using BAML.WebApp.ViewModels.Base;
using alarmclockkisser.MediaHandling;

namespace BAML.WebApp.ViewModels;

public class InferenceViewModel : PageModelBase
{
    private readonly IApiClientService _apiClient;

    public List<IMediaInfo> AvailableAudios { get; set; } = [];
    public List<SessionInfo> AvailableSessions { get; set; } = [];
    public AudioInferenceResponse? LastResult { get; set; }

    // Inference parameters
    public Guid? SelectedAudioId { get; set; }
    public Guid? SelectedSessionId { get; set; }
    public AudioFeatureKind SelectedFeature { get; set; } = AudioFeatureKind.LogMel;
    public int TargetSampleRate { get; set; } = 32000;
    public int NumMelBands { get; set; } = 128;
    public int FftSize { get; set; } = 2048;
    public int HopLength { get; set; } = 512;
    public int Channels { get; set; } = 1;
    public int FixedFeatureLength { get; set; } = 96;
    public bool Mono { get; set; } = true;
    public bool Normalize { get; set; } = true;

    public bool CanRunInference => SelectedAudioId.HasValue && !IsLoading;

    public InferenceViewModel(IApiClientService apiClient, INotificationService notification) 
        : base(notification)
    {
        _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
    }

    public async Task LoadDataAsync()
    {
        await ExecuteAsync(async () =>
        {
            var mediaTask = _apiClient.ListMediaAsync("audio");
            var sessionsTask = _apiClient.ListSessionsAsync();

            await Task.WhenAll(mediaTask, sessionsTask);

            AvailableAudios = mediaTask.Result ?? [];
            AvailableSessions = sessionsTask.Result ?? [];
        }, "Fehler beim Laden der Daten");
    }

    public async Task RunInferenceAsync()
    {
        if (!SelectedAudioId.HasValue)
        {
            Notification.Warning("Bitte wähle zuerst eine Audio-Datei");
            return;
        }

        await ExecuteAsync(async () =>
        {
            var result = await _apiClient.RunAudioInferenceAsync(
                audioId: SelectedAudioId.Value,
                sessionId: SelectedSessionId,
                feature: SelectedFeature,
                targetSampleRate: TargetSampleRate,
                numMelBands: NumMelBands,
                fftSize: FftSize,
                hopLength: HopLength,
                channels: Channels,
                fixedFeatureLength: FixedFeatureLength,
                mono: Mono,
                normalize: Normalize);

            if (result != null)
            {
                LastResult = result;
                Notification.Success($"Inferenz abgeschlossen in {result.DurationMs}ms");
            }
        }, "Inferenz fehlgeschlagen");
    }
}