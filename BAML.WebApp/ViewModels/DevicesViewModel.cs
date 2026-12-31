using BAML.Client;
using BAML.Runtime;
using BAML.WebApp.Services;
using BAML.WebApp.ViewModels.Base;

namespace BAML.WebApp.ViewModels;

public class DevicesViewModel : PageModelBase
{
    private readonly IApiClientService _apiClient;

    public List<OnnxDeviceInfo> Devices { get; set; } = [];

    public bool HasDevices => Devices.Count > 0;

    public DevicesViewModel(IApiClientService apiClient, INotificationService notification) 
        : base(notification)
    {
        _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
    }

    public async Task LoadDevicesAsync()
    {
        await ExecuteAsync(async () =>
        {
            var devices = await _apiClient.GetDevicesAsync();
            Devices = devices ?? [];
        }, "Error loading devices");
    }
}