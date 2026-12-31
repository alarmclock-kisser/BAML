using Microsoft.AspNetCore.Mvc;
using alarmclockkisser.MediaHandling;
using Microsoft.Extensions.Logging;
using NAudio.Lame;

namespace BAML.Api.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class MediaController : ControllerBase
    {
        private readonly AudioCollection AudioC;
        private readonly ImageCollection ImageC;
        private readonly ILogger<MediaController> _logger;

        // Supported audio and image extensions
        private static readonly HashSet<string> AudioExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".wav", ".mp3", ".flac", ".ogg"
        };

        private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tiff", ".tif"
        };

        public MediaController(AudioCollection audioCollection, ImageCollection imageCollection, ILogger<MediaController> logger)
        {
            this.AudioC = audioCollection;
            this.ImageC = imageCollection;
            this._logger = logger;
        }

        /// <summary>
        /// List all media objects (audio and images combined).
        /// </summary>
        /// <param name="type">Optional filter: "audio", "image", or leave empty for all.</param>
        /// <returns>A list of all media metadata.</returns>
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [Tags("Media")]
        public async Task<ActionResult<List<IMediaInfo>>> ListAllAsync([FromQuery] string? type = null)
        {
            try
            {
                _logger.LogInformation("Listing all media objects (filter: {Type})", type ?? "all");
                
                var result = new List<IMediaInfo>();

                // Include audio if no filter or filter matches
                if (string.IsNullOrEmpty(type) || type.Equals("audio", StringComparison.OrdinalIgnoreCase))
                {
                    var audios = AudioC.Audios.Select(a => (IMediaInfo)new AudioInfo(a));
                    result.AddRange(audios);
                }

                // Include images if no filter or filter matches
                if (string.IsNullOrEmpty(type) || type.Equals("image", StringComparison.OrdinalIgnoreCase))
                {
                    var images = ImageC.Images.Select(img => (IMediaInfo)new ImageInfo(img));
                    result.AddRange(images);
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error listing media objects");
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error listing media: {ex.Message}");
            }
        }

        /// <summary>
        /// Get information about a specific media object.
        /// </summary>
        /// <param name="id">The unique identifier of the media object.</param>
        /// <returns>Media metadata (audio or image info).</returns>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [Tags("Media")]
        public async Task<ActionResult<IMediaInfo>> GetMediaInfoAsync(Guid id)
        {
            try
            {
                _logger.LogInformation("Getting media info for {Id}", id);
                
                // Try audio first
                var audio = AudioC[id];
                if (audio != null)
                {
                    return Ok(new AudioInfo(audio));
                }

                // Try image
                var image = ImageC[id];
                if (image != null)
                {
                    return Ok(new ImageInfo(image));
                }

                _logger.LogWarning("Media not found: {Id}", id);
                return NotFound();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting media info for {Id}", id);
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error getting media info: {ex.Message}");
            }
        }

        /// <summary>
        /// Get the full media data (Base64-encoded) for a specific media object.
        /// </summary>
        /// <param name="id">The unique identifier of the media object.</param>
        /// <returns>Media data with Base64 payload and metadata.</returns>
        [HttpGet("{id:guid}/data")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [Tags("Media")]
        public async Task<ActionResult<IMediaData>> GetMediaDataAsync(Guid id)
        {
            try
            {
                _logger.LogInformation("Getting media data for {Id}", id);
                
                // Try audio first
                var audio = AudioC[id];
                if (audio != null)
                {
                    var audioData = new AudioData(audio);
                    return Ok(audioData);
                }

                // Try image
                var image = ImageC[id];
                if (image != null)
                {
                    var imageData = new ImageData(image);
                    return Ok(imageData);
                }

                _logger.LogWarning("Media data not found: {Id}", id);
                return NotFound();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting media data for {Id}", id);
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error getting media data: {ex.Message}");
            }
        }

        /// <summary>
        /// Returns the waveform image of an audio object as PNG.
        /// </summary>
        /// <param name="id">The unique identifier of the audio object.</param>
        /// <param name="width">Image width in pixels (default: 800).</param>
        /// <param name="height">Image height in pixels (default: 300).</param>
        /// <param name="samplesPerPixel">Number of samples to aggregate per pixel column (default: 1).</param>
        /// <param name="offsetTime">Start time offset in seconds (default: 0.0).</param>
        /// <param name="drawSeparateChannels">Draw each channel separately (default: false).</param>
        /// <param name="graphColor">Graph color as hex string, e.g. "#FF5722" (default: null = auto).</param>
        /// <param name="backColor">Background color as hex string, e.g. "#FFFFFF" (default: null = auto).</param>
        /// <returns>PNG image of the waveform.</returns>
        [HttpGet("{id:guid}/waveform")]
        [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [Tags("Media")]
        public async Task<ActionResult> GetWaveformAsync(
            Guid id,
            [FromQuery] int width = 800,
            [FromQuery] int height = 300,
            [FromQuery] int samplesPerPixel = 1,
            [FromQuery] double offsetTime = 0.0,
            [FromQuery] bool drawSeparateChannels = false,
            [FromQuery] string? graphColor = null,
            [FromQuery] string? backColor = null)
        {
            try
            {
                var audio = AudioC[id];
                if (audio == null)
                {
                    _logger.LogWarning("Audio not found for waveform: {Id}", id);
                    return NotFound();
                }

                _logger.LogInformation(
                    "Generating waveform for {Id}: {Width}x{Height}, spp={SamplesPerPixel}, offset={OffsetTime}s, separate={DrawSeparateChannels}, graph={GraphColor}, back={BackColor}",
                    id, width, height, samplesPerPixel, offsetTime, drawSeparateChannels, graphColor ?? "auto", backColor ?? "auto");

                // Default maxWorkers: min(4, processorCount / 2), at least 1.
                int maxWorkers = Math.Max(1, Math.Min(4, Environment.ProcessorCount / 2));

                var imageObj = await audio.GenerateWaveformImageAsync(
                    width, height, samplesPerPixel, offsetTime, drawSeparateChannels, graphColor, backColor, maxWorkers);

                if (imageObj == null)
                {
                    _logger.LogError("Failed to generate waveform image: {Id}", id);
                    return BadRequest("Failed to generate waveform image");
                }

                // MediaHandling 1.4.1 fixes the invalid GDI+ bitmap: encode directly as PNG.
                byte[] byteArray = await imageObj.GetImageAsFileFormatAsync(System.Drawing.Imaging.ImageFormat.Png);

                _logger.LogInformation("Waveform generated for {Id}: {Size} bytes", id, byteArray.Length);
                return File(byteArray, "image/png", $"waveform_{id}.png");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating waveform for {Id}", id);
                return BadRequest($"Error generating waveform: {ex.Message}");
            }
        }

        /// <summary>
        /// Upload and import a media file (audio or image automatically detected).
        /// </summary>
        /// <param name="file">The media file to upload (WAV, MP3, FLAC, OGG, PNG, JPG, BMP, etc.).</param>
        /// <returns>The imported media object info.</returns>
        [HttpPost("upload")]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [Tags("Media")]
        public async Task<ActionResult<IMediaInfo>> UploadAsync(IFormFile file)
        {
            try
            {
                if (file == null || file.Length == 0)
                {
                    _logger.LogWarning("Upload request had no file");
                    return BadRequest("No file provided");
                }

                var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                
                // Detect media type by extension
                bool isAudio = AudioExtensions.Contains(extension);
                bool isImage = ImageExtensions.Contains(extension);

                if (!isAudio && !isImage)
                {
                    _logger.LogWarning("Unsupported file type: {Extension}", extension);
                    return BadRequest($"Unsupported file type: {extension}. Supported: {string.Join(", ", AudioExtensions.Concat(ImageExtensions))}");
                }

                _logger.LogInformation("Uploading {Type} file: {FileName}", isAudio ? "audio" : "image", file.FileName);

                using var stream = file.OpenReadStream();
                var filePath = Path.Combine(Path.GetTempPath(), file.FileName);
                
                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await stream.CopyToAsync(fileStream);
                }

                if (isAudio)
                {
                    var audio = await AudioC.ImportAudioAsync(filePath);
                    
                    if (audio == null)
                    {
                        _logger.LogError("Failed to import audio: {FileName}", file.FileName);
                        return BadRequest("Failed to decode audio file");
                    }

                    // Preserve original filename and clear temp path reference
                    audio.Name = file.FileName;
                    audio.FilePath = string.Empty;

                    _logger.LogInformation("Successfully imported audio: {Id} as {Name}", audio.Id, audio.Name);
                    return Created($"/Media/{audio.Id}", new AudioInfo(audio));
                }
                else // isImage
                {
                    var image = await ImageC.LoadImageAsync(filePath, file.FileName);
                    
                    if (image == null)
                    {
                        _logger.LogError("Failed to import image: {FileName}", file.FileName);
                        return BadRequest("Failed to load image file");
                    }

                    // Preserve original filename and clear temp path reference
                    image.Name = file.FileName;
                    image.FilePath = string.Empty;

                    _logger.LogInformation("Successfully imported image: {Id} as {Name}", image.Id, image.Name);
                    return Created($"/Media/{image.Id}", new ImageInfo(image));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading file");
                return BadRequest($"Error uploading file: {ex.Message}");
            }
        }

        /// <summary>
        /// Download a media object with full format support.
        /// </summary>
        /// <param name="id">The unique identifier of the media object.</param>
        /// <param name="format">
        /// Output format: "wav", "mp3", "png", "bmp", "jpg", "jpeg".  
        /// Defaults to original format or best quality.
        /// </param>
        /// <param name="bitrate">For MP3: bitrate in kbps (e.g., 128, 192, 320). For WAV: bit depth (16 or 32). Optional.</param>
        /// <returns>The media file in the requested format.</returns>
        [HttpGet("{id:guid}/download")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [Tags("Media")]
        public async Task<ActionResult> DownloadAsync(
            Guid id, 
            [FromQuery] string format = "wav",
            [FromQuery] int? bitrate = null)
        {
            try
            {
                _logger.LogInformation("Downloading media {Id}, format: {Format}, bitrate: {Bitrate}", 
                    id, format, bitrate?.ToString() ?? "default");
                
                var outputFormat = format.ToLowerInvariant();
                
                // Try audio first
                var audio = AudioC[id];
                if (audio != null)
                {
                    byte[] audioBytes;
                    string contentType;
                    string fileName;
                    
                    switch (outputFormat)
                    {
                        case "wav":
                            // WAV with optional bit depth (defaults to 16)
                            int bitDepth = bitrate ?? 16;
                            
                            audioBytes = audio.GetWavBytes(bitDepth);
                            contentType = "audio/wav";
                            fileName = bitDepth == 16 
                                ? $"{audio.Name ?? id.ToString()}.wav"
                                : $"{audio.Name ?? id.ToString()}_{bitDepth}bit.wav";
                            _logger.LogInformation("Exporting audio as {BitDepth}-bit WAV: {Id}", bitDepth, id);
                            break;
                            
                        case "mp3":
                            // MP3 with optional bitrate (defaults to V0 quality)
                            if (bitrate.HasValue && (bitrate < 32 || bitrate > 320))
                            {
                                _logger.LogWarning("Invalid MP3 bitrate: {Bitrate}. Must be 32-320 kbps", bitrate);
                                return BadRequest("Invalid MP3 bitrate. Must be between 32 and 320 kbps.");
                            }
                            
                            if (bitrate.HasValue)
                            {
                                audioBytes = await audio.GetMp3BytesAsync(LAMEPreset.V0, bitrate.Value);
                                _logger.LogInformation("Exporting audio as MP3 at {Bitrate} kbps: {Id}", bitrate.Value, id);
                            }
                            else
                            {
                                audioBytes = await audio.GetMp3BytesAsync(LAMEPreset.V0, null);
                                _logger.LogInformation("Exporting audio as MP3 (V0 quality): {Id}", id);
                            }
                            contentType = "audio/mpeg";
                            fileName = $"{audio.Name ?? id.ToString()}.mp3";
                            break;
                            
                        default:
                            _logger.LogWarning("Unsupported audio format: {Format}", format);
                            return BadRequest($"Unsupported audio format: {format}. Supported: wav, mp3");
                    }
                    
                    if (audioBytes.Length == 0)
                    {
                        _logger.LogError("Failed to encode audio: {Id}", id);
                        return BadRequest("Failed to encode audio");
                    }

                    _logger.LogInformation("Successfully downloaded audio: {Id} as {Format}", id, outputFormat);
                    return File(audioBytes, contentType, fileName);
                }

                // Try image
                var image = ImageC[id];
                if (image != null)
                {
                    // Validate image format
                    var validImageFormats = new[] { "png", "bmp", "jpg", "jpeg" };
                    if (!validImageFormats.Contains(outputFormat))
                    {
                        _logger.LogWarning("Unsupported image format: {Format}", format);
                        return BadRequest($"Unsupported image format: {format}. Supported: png, bmp, jpg, jpeg");
                    }
                    
                    System.Drawing.Imaging.ImageFormat imageFormat = outputFormat switch
                    {
                        "png" => System.Drawing.Imaging.ImageFormat.Png,
                        "jpg" or "jpeg" => System.Drawing.Imaging.ImageFormat.Jpeg,
                        "bmp" => System.Drawing.Imaging.ImageFormat.Bmp,
                        _ => System.Drawing.Imaging.ImageFormat.Png
                    };
                    
                    var stream = await image.GetImageStreamAsync(outputFormat);
                    
                    if (stream == Stream.Null)
                    {
                        _logger.LogError("Failed to encode image: {Id}", id);
                        return BadRequest("Failed to encode image");
                    }

                    stream.Position = 0;
                    var fileName = $"{image.Name ?? id.ToString()}.{outputFormat}";
                    var contentType = $"image/{outputFormat}";
                    
                    _logger.LogInformation("Successfully downloaded image: {Id} as {Format}", id, outputFormat);
                    return File(stream, contentType, fileName);
                }

                _logger.LogWarning("Media not found for download: {Id}", id);
                return NotFound();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading media {Id}", id);
                return BadRequest($"Error downloading media: {ex.Message}");
            }
        }

        /// <summary>
        /// Delete a media object.
        /// </summary>
        /// <param name="id">The unique identifier of the media object to delete.</param>
        /// <returns>No content on success.</returns>
        [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [Tags("Media")]
        public async Task<ActionResult> DeleteAsync(Guid id)
        {
            try
            {
                _logger.LogInformation("Deleting media: {Id}", id);
                
                // Try audio first
                var audioRemoved = AudioC.RemoveAudio(id, disposeRemoved: true);
                if (audioRemoved)
                {
                    _logger.LogInformation("Successfully deleted audio: {Id}", id);
                    return NoContent();
                }

                // Try image
                var imageRemoved = ImageC.Remove(id);
                if (imageRemoved)
                {
                    _logger.LogInformation("Successfully deleted image: {Id}", id);
                    return NoContent();
                }

                _logger.LogWarning("Media not found for deletion: {Id}", id);
                return NotFound();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting media {Id}", id);
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error deleting media: {ex.Message}");
            }
        }
    }
}