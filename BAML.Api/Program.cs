
using alarmclockkisser.MediaHandling;
using BAML.Runtime;
using Scalar.AspNetCore;

namespace BAML.Api
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                Args = args,
                ContentRootPath = AppContext.BaseDirectory,
            });

            builder.Configuration.Sources.Clear();
            builder.Configuration
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);

            // Single appsettings.json for every environment (no environment-specific files).
            var rofmlOptions = new RoFMLogger.RollingFileMemoryLoggerOptions();
            builder.Configuration.GetSection("RoFMLogger").Bind(rofmlOptions);

            // Write RoFMLogger log files into BAML.Shared\Logs\Server inside the repository (not under bin).
            var repoLogsDir = Path.Combine(FindRepositoryRoot(AppContext.BaseDirectory), "BAML.Shared", "Logs", "Server");
            Directory.CreateDirectory(repoLogsDir);
            rofmlOptions.LogDirectory = repoLogsDir;
            rofmlOptions.SaveToRepository = true;
            rofmlOptions.SaveToRepositoryCustomFilePath = repoLogsDir;

            var rofmLogger = new RoFMLogger.RollingFileMemoryLogger(rofmlOptions);
            rofmLogger.ConfigureSaveToRepository(true, repoLogsDir, rofmlOptions.MaxRepositoryLogFiles);
            builder.Services.AddSingleton<RoFMLogger.RollingFileMemoryLogger>(rofmLogger);
            builder.Services.AddSingleton<RoFMLogger.IRollingFileMemoryLogger>(rofmLogger);
            builder.Services.AddSingleton<ILogger>(rofmLogger);

            // Route ILogger<T> (controllers etc.) through the same RoFMLogger instance.
            builder.Services.AddSingleton(typeof(ILogger<>), typeof(BAML.Api.Logging.RoFMLoggerBridge<>));


            // Add services to the container.
            builder.Services.AddSingleton<AudioCollection>();
            builder.Services.AddSingleton<ImageCollection>();

            // OnnxModelStore reads directory from appsettings; empty/null falls back to MyDocuments\ONNX\.
            var onnxModelsDirectory = builder.Configuration.GetValue<string>("OnnxModelsDirectory");
            builder.Services.AddSingleton(sp =>
            {
                var logger = sp.GetRequiredService<RoFMLogger.RollingFileMemoryLogger>();
                return new OnnxModelStore(logger, string.IsNullOrWhiteSpace(onnxModelsDirectory) ? null : onnxModelsDirectory);
            });

            builder.Services.AddSingleton(sp =>
            {
                var logger = sp.GetRequiredService<RoFMLogger.RollingFileMemoryLogger>();
                var store = sp.GetRequiredService<OnnxModelStore>();
                return new DirectMlService(store, logger);
            });
            builder.Services.AddSingleton<TokenizerService>();

            builder.Services.AddControllers();
            builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
            {
                options.MultipartBodyLengthLimit = 256 * 1024 * 1024;
                options.ValueLengthLimit = int.MaxValue;
                options.MultipartHeadersLengthLimit = int.MaxValue;
            });

            // Raise the Kestrel request body limit to 256 MB (default is ~28.6 MB,
            // which resets large media uploads before MVC form parsing kicks in).
            builder.WebHost.ConfigureKestrel(serverOptions =>
            {
                serverOptions.Limits.MaxRequestBodySize = 256 * 1024 * 1024;
                serverOptions.Limits.MaxRequestBufferSize = 256 * 1024 * 1024;
            });

            builder.Services.AddOpenApi();
            
            // Add SignalR for log streaming
            builder.Services.AddSignalR();
            builder.Services.AddSingleton<BAML.Shared.Hubs.LogBroadcaster>();

            // CORS: allow the WebApp (localhost:8432 / 18432) to call the API and connect to SignalR.
            builder.Services.AddCors(options =>
            {
                options.AddDefaultPolicy(policy => policy
                    .SetIsOriginAllowed(origin =>
                        origin.StartsWith("http://localhost:8432", StringComparison.OrdinalIgnoreCase) ||
                        origin.StartsWith("https://localhost:18432", StringComparison.OrdinalIgnoreCase) ||
                        origin.StartsWith("http://localhost:8431", StringComparison.OrdinalIgnoreCase) ||
                        origin.StartsWith("https://localhost:18431", StringComparison.OrdinalIgnoreCase))
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials());
            });

            var app = builder.Build();

            // Instantiate the log broadcaster so it subscribes to logger events at startup.
            _ = app.Services.GetRequiredService<BAML.Shared.Hubs.LogBroadcaster>();

            // Start/stop background logging with the application lifetime (AsynCUDA pattern).
            var rofmLoggerInstance = app.Services.GetRequiredService<RoFMLogger.IRollingFileMemoryLogger>();
            app.Lifetime.ApplicationStarted.Register(() =>
            {
                rofmLoggerInstance.LogInfo("BAML.Api started.");
                rofmLoggerInstance.StartBackgroundWriter(app.Lifetime.ApplicationStopping);
            });
            app.Lifetime.ApplicationStopped.Register(() =>
            {
                try
                {
                    rofmLoggerInstance.SaveToRepository(forceSave: true);
                    rofmLoggerInstance.LogInfo("BAML.Api stopped. Logs saved.");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error saving logs on shutdown: {ex.Message}");
                }
            });

            // Configure the HTTP request pipeline.
            // OpenAPI document + Scalar UI are available in every environment.
            app.MapOpenApi();
            app.MapScalarApiReference();
            app.MapGet("/", () => Results.Redirect("/scalar"));

            app.UseHttpsRedirection();

            app.UseCors();

            app.UseAuthorization();


            app.MapControllers();
            
            // Map SignalR hub for logs
            app.MapHub<BAML.Shared.Hubs.LogHub>("/hubs/log");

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
}
