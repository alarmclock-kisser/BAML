using System.ComponentModel.DataAnnotations;

namespace BAML.Runtime
{
    /// <summary>
    /// Request DTO for loading an ONNX model repository with all weight files and tokenizer.
    /// </summary>
    public sealed class LoadModelRepoRequest
    {
        [Required]
        public string ModelRepoId { get; set; } = string.Empty;
        
        public ExecutionProviderType PreferredProvider { get; set; } = ExecutionProviderType.DirectML;
        public bool LoadTokenizer { get; set; } = true;
        public int DeviceId { get; set; } = 0;
    }

    /// <summary>
    /// Compact session info for API responses (replaces ModelSessionInfo + LoadedModelRepoInfo).
    /// </summary>
    public sealed class SessionInfo
    {
        public Guid SessionId { get; set; }
        public string ModelFile { get; set; } = string.Empty;
        public string DeviceName { get; set; } = string.Empty;
        public ExecutionProviderType Provider { get; set; }
        public IReadOnlyList<string> Inputs { get; set; } = [];
        public IReadOnlyList<string> Outputs { get; set; } = [];
        public bool IsActive { get; set; }
        public DateTime LoadedAt { get; set; }
    }

    /// <summary>
    /// Repository load result with sessions and tokenizer status.
    /// </summary>
    public sealed class RepoLoadResult
    {
        public string RepoId { get; set; } = string.Empty;
        public string RepoPath { get; set; } = string.Empty;
        public List<SessionInfo> Sessions { get; set; } = [];
        public bool TokenizerLoaded { get; set; }
        public string? TokenizerPath { get; set; }
        public int TokenizerVocabSize { get; set; }
    }

    /// <summary>
    /// Detailed repository info with repo object, sessions, and tokenizer.
    /// </summary>
    public sealed class RepoDetails
    {
        public OnnxModelRepo Repo { get; set; } = null!;
        public List<SessionInfo> LoadedSessions { get; set; } = [];
        public string? TokenizerPath { get; set; }
        public bool HasTokenizer { get; set; }
    }

    /// <summary>
    /// Request DTO for running inference.
    /// </summary>
    public sealed class RunInferenceRequest
    {
        public string InputName { get; set; } = string.Empty;
        public float[] Data { get; set; } = [];
        public long[] Shape { get; set; } = [];
    }
}