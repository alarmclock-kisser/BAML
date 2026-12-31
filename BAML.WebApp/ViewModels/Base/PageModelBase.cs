using BAML.WebApp.Services;
using MudBlazor;

namespace BAML.WebApp.ViewModels.Base;

public abstract class PageModelBase
{
    protected readonly INotificationService Notification;

    protected PageModelBase(INotificationService notification)
    {
        Notification = notification ?? throw new ArgumentNullException(nameof(notification));
    }

    public bool IsLoading { get; set; }
    public string? Error { get; set; }
    public bool HasError => !string.IsNullOrEmpty(Error);

    protected async Task ExecuteAsync(Func<Task> operation, string? errorMessage = null)
    {
        IsLoading = true;
        Error = null;

        try
        {
            await operation();
        }
        catch (Exception ex)
        {
            Error = errorMessage ?? $"An error occurred: {ex.Message}";
            Notification.Error(Error);
        }
        finally
        {
            IsLoading = false;
        }
    }

    protected async Task<T?> ExecuteAsync<T>(Func<Task<T>> operation, string? errorMessage = null)
    {
        IsLoading = true;
        Error = null;

        try
        {
            return await operation();
        }
        catch (Exception ex)
        {
            Error = errorMessage ?? $"An error occurred: {ex.Message}";
            Notification.Error(Error);
            return default;
        }
        finally
        {
            IsLoading = false;
        }
    }
}