using System.Text.Json;
using System.Text.Json.Serialization;
using alarmclockkisser.MediaHandling;

namespace BAML.Client
{
    /// <summary>
    /// Polymorphic converter for the IMediaInfo interface. System.Text.Json cannot
    /// instantiate interfaces, so this converter reads the JSON object, inspects the
    /// "mediaType" discriminator and materialises AudioInfo or ImageInfo accordingly.
    /// </summary>
    public sealed class MediaInfoJsonConverter : JsonConverter<IMediaInfo>
    {
        public override IMediaInfo? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            var mediaType = root.TryGetProperty("mediaType", out var mt)
                ? mt.GetString()
                : null;

            var raw = root.GetRawText();

            return mediaType?.ToLowerInvariant() switch
            {
                "audio" => JsonSerializer.Deserialize<AudioInfo>(raw, options),
                "image" => JsonSerializer.Deserialize<ImageInfo>(raw, options),
                _ => null
            };
        }

        public override void Write(Utf8JsonWriter writer, IMediaInfo value, JsonSerializerOptions options)
        {
            // Serialize the concrete type (AudioInfo / ImageInfo) directly.
            JsonSerializer.Serialize(writer, value, value.GetType(), options);
        }
    }
}