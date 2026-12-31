using BAML.Client;
using BAML.WebApp.Services;
using BAML.WebApp.ViewModels.Base;
using alarmclockkisser.MediaHandling;

namespace BAML.WebApp.ViewModels;

public class MediaLibraryViewModel : PageModelBase
{
    private readonly IApiClientService _apiClient;

    public List<IMediaInfo> MediaItems { get; set; } = [];
    public string? FilterType { get; set; }

    public bool HasMedia => MediaItems.Count > 0;
    public int AudioCount => MediaItems.Count(m => m is AudioInfo);
    public int ImageCount => MediaItems.Count(m => m is ImageInfo);

    public IEnumerable<IMediaInfo> FilteredMedia => 
        string.IsNullOrEmpty(FilterType) 
            ? MediaItems 
            : MediaItems.Where(m => m.MediaType.Equals(FilterType, StringComparison.OrdinalIgnoreCase));

    public MediaLibraryViewModel(IApiClientService apiClient, INotificationService notification) 
        : base(notification)
    {
        _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
    }

    public async Task LoadMediaAsync()
    {
        await ExecuteAsync(async () =>
        {
            var media = await _apiClient.ListMediaAsync();
            MediaItems = media ?? [];
        }, "Error loading media");
    }

    public async Task UploadFileAsync(Stream fileStream, string fileName, string contentType)
    {
        await ExecuteAsync(async () =>
        {
            var result = await _apiClient.UploadMediaAsync(fileStream, fileName, contentType);
            if (result == null)
            {
                throw new InvalidOperationException($"Upload of '{fileName}' failed - check the server log for details.");
            }

            Notification.Success($"File '{fileName}' uploaded successfully");
            await LoadMediaAsync();
        }, "Upload failed");
    }

    public async Task DeleteMediaAsync(Guid id)
    {
        await ExecuteAsync(async () =>
        {
            var success = await _apiClient.DeleteMediaAsync(id);
            if (success)
            {
                Notification.Success("Media deleted");
                await LoadMediaAsync();
            }
        }, "Delete failed");
    }

    /// <summary>Loads a waveform window as a base64 data URL (PNG).</summary>
    public async Task<string?> LoadWaveformAsync(Guid id, int samplesPerPixel, double offsetTime, int width = 1600, int height = 500)
    {
        return await ExecuteAsync(async () =>
        {
            var bytes = await _apiClient.GetWaveformAsync(id, width, height, samplesPerPixel, offsetTime);
            if (bytes == null || bytes.Length == 0)
            {
                throw new InvalidOperationException("Waveform generation failed - check the server log for details.");
            }

            return $"data:image/png;base64,{Convert.ToBase64String(bytes)}";
        }, "Error loading waveform");
    }

    public void SetFilter(string? type)
    {
        FilterType = type;
    }
}