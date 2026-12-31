using System.ComponentModel.DataAnnotations;

namespace BAML.Runtime
{
    /// <summary>
    /// Request DTO for running audio inference on an uploaded audio object.
    /// </summary>
    public sealed class AudioInferenceRequest
    {
        [Required]
        public Guid AudioId { get; set; }
        public Guid? SessionId { get; set; }
        public AudioFeatureKind Feature { get; set; } = AudioFeatureKind.LogMel;
        public int TargetSampleRate { get; set; }
        public int NumMelBands { get; set; } = 80;
        public int NumMfccCoefficients { get; set; } = 13;
        public int FftSize { get; set; } = 2048;
        public int HopLength { get; set; } = 512;
        public float FloorDb { get; set; } = -80f;
        public int Channels { get; set; } = 1;
        public bool Transpose { get; set; }
        public int FixedFeatureLength { get; set; }
        public int MaxFrames { get; set; }
        public bool Mono { get; set; } = true;
        public bool Normalize { get; set; }
    }

    /// <summary>
    /// Response DTO for audio inference results.
    /// </summary>
    public sealed class AudioInferenceResponse
    {
        public Guid SessionId { get; set; }
        public Guid AudioId { get; set; }
        public IReadOnlyList<string> InputNames { get; set; } = [];
        public IReadOnlyList<string> OutputNames { get; set; } = [];
        public Dictionary<string, TensorOutput> Outputs { get; set; } = [];
        public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;
        public long DurationMs { get; set; }
    }

    /// <summary>
    /// A single output tensor with shape and flat data.
    /// </summary>
    public sealed class TensorOutput
    {
        public long[] Shape { get; set; } = [];
        public float[] Data { get; set; } = [];
        public string ElementType { get; set; } = "float";
    }
}