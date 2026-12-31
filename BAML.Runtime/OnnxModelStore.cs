using Microsoft.Extensions.Logging;
using Microsoft.VisualBasic.FileIO;
using RoFMLogger;
using System;
using System.Collections.Generic;
using System.Text;

namespace BAML.Runtime
{
    public class OnnxModelStore
    {
        private readonly ILogger _logger;

        public string OnnxModelsDirectory { get; set; } = Path.Combine(SpecialDirectories.MyDocuments, "Models", "ONNX");

        public List<OnnxModelRepo> ModelRepositories { get; set; } = [];




        public OnnxModelStore(ILogger? logger, string? onnxModelsDirectory = null)
        {
            _logger = logger ?? new RollingFileMemoryLogger();
            if (!string.IsNullOrWhiteSpace(onnxModelsDirectory))
            {
                this.OnnxModelsDirectory = onnxModelsDirectory;
            }
            if (!Directory.Exists(this.OnnxModelsDirectory))
            {
                _logger.LogInformation($"Creating ONNX models directory: {this.OnnxModelsDirectory}");
                Directory.CreateDirectory(this.OnnxModelsDirectory);
            }

            this.ModelRepositories = GetModelRepositories(this.OnnxModelsDirectory).ToList();
        }




        public IEnumerable<OnnxModelRepo> GetModelRepositories(string? onnxModelsDirectory)
        {
            onnxModelsDirectory ??= this.OnnxModelsDirectory;
            if (!Directory.Exists(onnxModelsDirectory))
            {
                _logger.LogWarning($"ONNX models directory does not exist: {onnxModelsDirectory}");
                return [];
            }

            var modelDirectories = Directory.GetDirectories(onnxModelsDirectory);
            List<OnnxModelRepo> repos = modelDirectories.Select(dir => new OnnxModelRepo(dir)).Where(repo => OnnxModelRepo.IsValidOnnxModelRepo(repo.ModelRepoPath)).ToList();

            return repos;
        }

    }



    public class OnnxModelRepo
    {
        public string ModelId { get; set; } = " - ";

        public string ModelRepoPath { get; set; } = string.Empty;

        public IEnumerable<string> ModelWeightsFiles { get; set; } = [];
        public IEnumerable<string> ModelConfigFiles { get; set; } = [];

        // Extended properties for API responses
        public int WeightsFilesCount => ModelWeightsFiles.Count();
        public int ConfigFilesCount => ModelConfigFiles.Count();
        public bool IsLoaded { get; set; }
        public int LoadedSessionCount { get; set; }

        public OnnxModelRepo(string modelDirectory)
        {
            this.ModelRepoPath = Path.GetFullPath(modelDirectory);
            this.ModelId = Path.GetFileName(this.ModelRepoPath);
            this.ModelWeightsFiles = Directory.GetFiles(this.ModelRepoPath, "*.onnx", System.IO.SearchOption.TopDirectoryOnly);
            this.ModelConfigFiles = Directory.GetFiles(this.ModelRepoPath, "*.json", System.IO.SearchOption.TopDirectoryOnly);
        }

        public static bool IsValidOnnxModelRepo(string modelDirectory)
        {
            if (!Directory.Exists(modelDirectory))
            {
                return false;
            }
            // Repo is valid if it has at least one .onnx weights file.
            // Config files (.json) are optional - many models (e.g. BirdNET) ship as
            // a single .onnx file without accompanying metadata.
            var weightsFiles = Directory.GetFiles(modelDirectory, "*.onnx", System.IO.SearchOption.TopDirectoryOnly);
            return weightsFiles.Length > 0;
        }
    }
}
