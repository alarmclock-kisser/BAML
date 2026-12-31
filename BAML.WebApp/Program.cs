using BAML.Client;
using BAML.WebApp.Components;
using BAML.WebApp.Services;
using MudBlazor.Services;
using RoFMLogger;

namespace BAML.WebApp;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Add services to the container.
        builder.Services.AddRazorComponents()
            .AddInteractiveServerComponents();

        // Add MudBlazor services
        builder.Services.AddMudServices();

        // Configure RoFMLogger for WebApp (Client logs)
        var repoLogsDir = Path.Combine(FindRepositoryRoot(AppContext.BaseDirectory), "BAML.Shared", "Logs", "Client");
        Directory.CreateDirectory(repoLogsDir);
        
        var rofmlOptions = new RollingFileMemoryLoggerOptions
        {
            LogDirectory = repoLogsDir,
            SaveToRepository = true,
            SaveToRepositoryCustomFilePath = repoLogsDir
        };
        
        var rofmLogger = new RollingFileMemoryLogger(rofmlOptions);
        rofmLogger.ConfigureSaveToRepository(true, repoLogsDir, rofmlOptions.MaxRepositoryLogFiles);
        
        builder.Services.AddSingleton<RollingFileMemoryLogger>(rofmLogger);
        builder.Services.AddSingleton<IRollingFileMemoryLogger>(rofmLogger);

        // Configure ApiClient
        builder.Services.AddSingleton(sp =>
        {
            var config = new ApiClientConfiguration
            {
                ApiBaseUrl = builder.Configuration["BamlApi:BaseUrl"] ?? "http://localhost:8431",
                LogLevel = builder.Configuration.GetValue<int>("BamlApi:LogLevel", 5)
            };
            return new ApiClient(config, sp.GetRequiredService<IRollingFileMemoryLogger>());
        });

        // Register application services
        builder.Services.AddSingleton<IApiClientService, ApiClientService>();
        builder.Services.AddScoped<INotificationService, NotificationService>();
        builder.Services.AddScoped<IFileUploadService, FileUploadService>();
        
        // Register ViewModels
        builder.Services.AddScoped<BAML.WebApp.ViewModels.MediaLibraryViewModel>();
        builder.Services.AddScoped<BAML.WebApp.ViewModels.ModelRepositoriesViewModel>();
        builder.Services.AddScoped<BAML.WebApp.ViewModels.InferenceViewModel>();
        builder.Services.AddScoped<BAML.WebApp.ViewModels.DevicesViewModel>();

        var app = builder.Build();

        // Set UI context for the logger (required for UI assemblies like this WebApp)
        // and start/stop background logging with the application lifetime (AsynCUDA pattern).
        var logger = app.Services.GetRequiredService<IRollingFileMemoryLogger>();
        var syncContext = new SynchronizationContext();
        SynchronizationContext.SetSynchronizationContext(syncContext);
        logger.SetUiContext(syncContext);

        app.Lifetime.ApplicationStarted.Register(() =>
        {
            logger.LogInfo("BAML.WebApp started.");
            logger.StartBackgroundWriter(app.Lifetime.ApplicationStopping);
        });
        app.Lifetime.ApplicationStopped.Register(() =>
        {
            try
            {
                logger.SaveToRepository(forceSave: true);
                logger.LogInfo("BAML.WebApp stopped. Logs saved.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving logs on shutdown: {ex.Message}");
            }
        });

        // Configure the HTTP request pipeline.
        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Error");
            app.UseHsts();
        }

        app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
        app.UseHttpsRedirection();

        app.UseAntiforgery();

        app.MapStaticAssets();
        app.MapRazorComponents<App>()
            .AddInteractiveServerRenderMode();

        app.Run();
    }
    
    private static string FindRepositoryRoot(string startDirectory)
    {
        var dir = new DirectoryInfo(startDirectory);
        while (dir != null &&
               !dir.EnumerateFiles("*.slnx").Any() &&
               !dir.EnumerateFiles("*.sln").Any())
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? startDirectory;
    }
}