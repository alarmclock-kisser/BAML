# Download Endpunkt - Vollständige Format-Unterstützung

## Übersicht

Der Download-Endpunkt unterstützt **alle Formate** von MediaHandling mit optionaler Bitrate/Bit-Tiefe:

```
GET /Media/{id}/download?format={format}&bitrate={bitrate}
```

---

## Unterstützte Formate

### Audio-Formate

| Format | Parameter | Beschreibung |
|--------|-----------|--------------|
| `wav` | `bitrate=16` oder `bitrate=32` | WAV mit 16-bit oder 32-bit PCM (Standard: 16-bit) |
| `mp3` | `bitrate=32-320` | MP3 mit LAME-Encoder (Standard: V0 Qualität) |

### Bild-Formate

| Format | Parameter | Beschreibung |
|--------|-----------|--------------|
| `png` | - | PNG (Standard) |
| `bmp` | - | Windows Bitmap |
| `jpg` | - | JPEG |
| `jpeg` | - | JPEG (Alias) |

---

## Beispiele

### Audio-Downloads

#### 1. WAV 16-bit (Standard)
```bash
GET /Media/abc-123-def/download?format=wav
```
**Antwort:** `audio/wav` - 16-bit PCM WAV

#### 2. WAV 32-bit
```bash
GET /Media/abc-123-def/download?format=wav&bitrate=32
```
**Antwort:** `audio/wav` - 32-bit PCM WAV  
**Dateiname:** `{name}_32bit.wav`

#### 3. MP3 mit fester Bitrate
```bash
# 128 kbps
GET /Media/abc-123-def/download?format=mp3&bitrate=128

# 192 kbps
GET /Media/abc-123-def/download?format=mp3&bitrate=192

# 320 kbps (beste Qualität)
GET /Media/abc-123-def/download?format=mp3&bitrate=320
```
**Antwort:** `audio/mpeg` - MP3 mit angegebener Bitrate

#### 4. MP3 mit V0 Qualität (Standard)
```bash
GET /Media/abc-123-def/download?format=mp3
```
**Antwort:** `audio/mpeg` - MP3 mit höchster VBR-Qualität (V0)

---

### Bild-Downloads

#### 1. PNG (Standard)
```bash
GET /Media/xyz-789-uvw/download?format=png
```

#### 2. BMP
```bash
GET /Media/xyz-789-uvw/download?format=bmp
```

#### 3. JPG/JPEG
```bash
GET /Media/xyz-789-uvw/download?format=jpg
# oder
GET /Media/xyz-789-uvw/download?format=jpeg
```

---

## Parameter-Validierung

### Audio

#### WAV
- **bitrate:** Muss 16 oder 32 sein
- **Fehler bei:** `bitrate=24` → `400 Bad Request: "Invalid WAV bit depth. Must be 16 or 32."`

#### MP3
- **bitrate:** Muss zwischen 32 und 320 kbps liegen
- **Fehler bei:** `bitrate=500` → `400 Bad Request: "Invalid MP3 bitrate. Must be between 32 and 320 kbps."`
- **Fehler bei:** `bitrate=16` → `400 Bad Request: "Invalid MP3 bitrate. Must be between 32 and 320 kbps."`

### Bild
- **format:** Muss eine der unterstützten Formaten sein (png, bmp, jpg, jpeg)
- **Fehler bei:** `format=gif` → `400 Bad Request: "Unsupported image format: gif. Supported: png, bmp, jpg, jpeg"`

---

## Vollständige Beispiele

### cURL

```bash
# Audio als WAV 16-bit
curl -X GET "https://localhost:5001/Media/abc-123-def/download?format=wav" \
  -o audio_16bit.wav

# Audio als WAV 32-bit
curl -X GET "https://localhost:5001/Media/abc-123-def/download?format=wav&bitrate=32" \
  -o audio_32bit.wav

# Audio als MP3 192 kbps
curl -X GET "https://localhost:5001/Media/abc-123-def/download?format=mp3&bitrate=192" \
  -o audio_192kbps.mp3

# Audio als MP3 (V0 Qualität)
curl -X GET "https://localhost:5001/Media/abc-123-def/download?format=mp3" \
  -o audio_v0.mp3

# Bild als PNG
curl -X GET "https://localhost:5001/Media/xyz-789-uvw/download?format=png" \
  -o image.png

# Bild als JPG
curl -X GET "https://localhost:5001/Media/xyz-789-uvw/download?format=jpg" \
  -o image.jpg
```

### JavaScript/Fetch

```javascript
// Audio als MP3 320 kbps
const audioResponse = await fetch('/Media/abc-123-def/download?format=mp3&bitrate=320');
const audioBlob = await audioResponse.blob();
const audioUrl = URL.createObjectURL(audioBlob);

// Bild als PNG
const imageResponse = await fetch('/Media/xyz-789-uvw/download?format=png');
const imageBlob = await imageResponse.blob();
const imageUrl = URL.createObjectURL(imageBlob);

// Download triggern
function downloadBlob(blob, filename) {
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = filename;
    a.click();
    URL.revokeObjectURL(url);
}

downloadBlob(audioBlob, 'song_320kbps.mp3');
downloadBlob(imageBlob, 'photo.png');
```

### C# HttpClient

```csharp
using var client = new HttpClient();

// Audio als MP3 192 kbps
var audioResponse = await client.GetAsync($"/Media/{id}/download?format=mp3&bitrate=192");
audioResponse.EnsureSuccessStatusCode();
var audioBytes = await audioResponse.Content.ReadAsByteArrayAsync();
await File.WriteAllBytesAsync("song_192kbps.mp3", audioBytes);

// Bild als PNG
var imageResponse = await client.GetAsync($"/Media/{id}/download?format=png");
imageResponse.EnsureSuccessStatusCode();
var imageBytes = await imageResponse.Content.ReadAsByteArrayAsync();
await File.WriteAllBytesAsync("photo.png", imageBytes);
```

---

## Implementierungsdetails

### Audio-Verarbeitung

```csharp
// WAV
int bitDepth = bitrate ?? 16;
audioBytes = audio.GetWavBytes(bitDepth);

// MP3
if (bitrate.HasValue)
    audioBytes = await audio.GetMp3BytesAsync(bitrate: bitrate.Value);
else
    audioBytes = await audio.GetMp3BytesAsync(); // V0 Qualität
```

### Bild-Verarbeitung

```csharp
System.Drawing.Imaging.ImageFormat imageFormat = outputFormat switch
{
    "png" => System.Drawing.Imaging.ImageFormat.Png,
    "jpg" or "jpeg" => System.Drawing.Imaging.ImageFormat.Jpeg,
    "bmp" => System.Drawing.Imaging.ImageFormat.Bmp,
    _ => System.Drawing.Imaging.ImageFormat.Png
};

var stream = await image.GetImageStreamAsync(outputFormat);
```

---

## Fehlerbehandlung

| Status | Fehler | Beispiel |
|--------|--------|----------|
| `400` | Ungültige WAV bit depth | `bitrate=24` |
| `400` | Ungültige MP3 bitrate | `bitrate=500` |
| `400` | Nicht unterstütztes Format | `format=gif` |
| `404` | Medium nicht gefunden | ID existiert nicht |
| `500` | Server-Fehler | Unerwartete Exception |

**Fehlerantwort-Format:**
```json
"Invalid WAV bit depth. Must be 16 or 32."
```

---

## Logging

Alle Downloads werden geloggt:

```csharp
_logger.LogInformation("Downloading media {Id}, format: {Format}, bitrate: {Bitrate}", 
    id, format, bitrate?.ToString() ?? "default");

_logger.LogInformation("Exporting audio as {BitDepth}-bit WAV: {Id}", bitDepth, id);
_logger.LogInformation("Exporting audio as MP3 at {Bitrate} kbps: {Id}", bitrate.Value, id);
_logger.LogInformation("Successfully downloaded audio: {Id} as {Format}", id, outputFormat);
```

---

## Best Practices

1. **Standard-Formate:** 
   - Audio: `wav` (16-bit) oder `mp3` (V0)
   - Bild: `png`

2. **Bitrate für MP3:**
   - 128 kbps: Gute Qualität, kleine Datei
   - 192 kbps: Sehr gute Qualität, mittelgroß
   - 320 kbps: Beste Qualität, größte Datei

3. **WAV bit depth:**
   - 16-bit: Standard, kompatibel
   - 32-bit: Höhere dynamische Palette, größere Datei

4. **Bildformate:**
   - PNG: Verlustfrei, mit Transparenz
   - JPG/JPEG: Komprimiert, kleiner
   - BMP: Unkomprimiert, sehr groß

---

## MediaHandling-Methoden

Der Endpunkt nutzt folgende MediaHandling-Methoden:

### Audio
- `GetWavBytes(int bits)` - WAV mit 16 oder 32 bit
- `GetMp3BytesAsync(int? bitrate)` - MP3 mit optionaler Bitrate

### Bild
- `GetImageStreamAsync(string format)` - Bild in gewünschtem Format

---

**Version:** 2.2.0  
**Zuletzt aktualisiert:** 30. Dezember 2026  
**Status:** ✅ Produktionsbereit