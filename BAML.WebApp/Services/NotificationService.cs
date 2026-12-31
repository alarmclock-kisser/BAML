using MudBlazor;

namespace BAML.WebApp.Services;

public class NotificationService : INotificationService
{
    public void Success(string message) => Show(message, Severity.Success);
    public void Error(string message) => Show(message, Severity.Error);
    public void Info(string message) => Show(message, Severity.Info);
    public void Warning(string message) => Show(message, Severity.Warning);

    private void Show(string message, Severity severity)
    {
        // Simple console-based notification for now
        Console.WriteLine($"[{severity}] {message}");
    }
}