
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

            // Write RoFMLogger log files into BAML.Shared\Logs inside the repository (not under bin).
            var repoLogsDir = Path.Combine(FindRepositoryRoot(AppContext.BaseDirectory), "BAML.Shared", "Logs");
            Directory.CreateDirectory(repoLogsDir);
            rofmlOptions.LogDirectory = repoLogsDir;
            rofmlOptions.SaveToRepository = true;
            rofmlOptions.SaveToRepositoryCustomFilePath = repoLogsDir;

            var rofmLogger = new RoFMLogger.RollingFileMemoryLogger(rofmlOptions);
            rofmLogger.ConfigureSaveToRepository(true, repoLogsDir, rofmlOptions.MaxRepositoryLogFiles);
            builder.Services.AddSingleton(rofmLogger);
            builder.Services.AddSingleton<ILogger>(rofmLogger);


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
            builder.Services.AddOpenApi();

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            // OpenAPI document + Scalar UI are available in every environment.
            app.MapOpenApi();
            app.MapScalarApiReference();
            app.MapGet("/", () => Results.Redirect("/scalar"));

            app.UseHttpsRedirection();

            app.UseAuthorization();


            app.MapControllers();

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
