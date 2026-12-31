using BAML.Client;
using BAML.Runtime;
using BAML.WebApp.Services;
using BAML.WebApp.ViewModels.Base;

namespace BAML.WebApp.ViewModels;

public class ModelRepositoriesViewModel : PageModelBase
{
    private readonly IApiClientService _apiClient;

    public List<OnnxModelRepo> Repositories { get; set; } = [];
    public OnnxModelRepo? SelectedRepository { get; set; }

    public bool HasRepositories => Repositories.Count > 0;

    public ModelRepositoriesViewModel(IApiClientService apiClient, INotificationService notification) 
        : base(notification)
    {
        _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
    }

    public async Task LoadRepositoriesAsync()
    {
        await ExecuteAsync(async () =>
        {
            var repos = await _apiClient.ListRepositoriesAsync();
            Repositories = repos ?? [];
        }, "Fehler beim Laden der Model-Repos");
    }

    public async Task LoadRepositoryAsync(string repoId)
    {
        await ExecuteAsync(async () =>
        {
            var result = await _apiClient.LoadRepositoryAsync(
                repoId: repoId,
                preferredProvider: ExecutionProviderType.DirectML,
                loadTokenizer: false);

            if (result != null)
            {
                Notification.Success($"Model '{repoId}' geladen");
                await LoadRepositoriesAsync();
            }
        }, $"Laden von '{repoId}' fehlgeschlagen");
    }

    public async Task UnloadRepositoryAsync(string repoId)
    {
        await ExecuteAsync(async () =>
        {
            var success = await _apiClient.UnloadRepositoryAsync(repoId);
            if (success)
            {
                Notification.Success($"Model '{repoId}' entladen");
                await LoadRepositoriesAsync();
            }
        }, $"Entladen von '{repoId}' fehlgeschlagen");
    }
}