# MediaController - Finale Implementierung mit Generischen Typen

## ✅ Alle Endpunkte mit korrekten Rückgabetypen

### 1. ListAllAsync
```csharp
[HttpGet]
public async Task<ActionResult<List<object>>> ListAllAsync([FromQuery] string? type = null)
```
**Gibt zurück:** `List<object>` (Array von AudioInfo/ImageInfo)

---

### 2. GetMediaInfoAsync
```csharp
[HttpGet("{id:guid}")]
public async Task<ActionResult<object>> GetMediaInfoAsync(Guid id)
```
**Gibt zurück:** `object` (AudioInfo oder ImageInfo)

---

### 3. GetMediaDataAsync ⭐ NEU
```csharp
[HttpGet("{id:guid}/data")]
public async Task<ActionResult<IMediaData>> GetMediaDataAsync(Guid id)
```
**Gibt zurück:** `IMediaData` (AudioData oder ImageData mit Base64-Payload)

**Beispiel-Antwort:**
```json
{
  "info": {
    "id": "abc-123-def",
    "name": "song.mp3",
    "mediaType": "audio",
    "sampleRate": 44100,
    "channels": 2,
    ...
  },
  "base64Data": "UklGRiQAAABXQVZFZm10IBAAAAABAAEARKwAAIhYAQACABAAZGF0YQAAAAA=",
  "mimeType": "audio/wav",
  "onGpu": false
}
```

**MediaHandling-Klassen:**
- `AudioData(AudioObj audioObj, int bits = 16)` - Audio mit Base64-WAV
- `ImageData(ImageObj imageObj, string format = "png")` - Bild mit Base64

---

### 4. UploadAsync
```csharp
[HttpPost("upload")]
public async Task<ActionResult<object>> UploadAsync(IFormFile file)
```
**Gibt zurück:** `object` (AudioInfo oder ImageInfo nach Erfolg)

---

### 5. DownloadAsync
```csharp
[HttpGet("{id:guid}/download")]
public async Task<ActionResult> DownloadAsync(
    Guid id, 
    [FromQuery] string format = "wav",
    [FromQuery] int? bitrate = null)
```
**Gibt zurück:** `FileResult` (binäre Datei)

**Formate:**
- Audio: `wav` (16/32-bit), `mp3` (32-320 kbps)
- Bild: `png`, `bmp`, `jpg`, `jpeg`

---

### 6. DeleteAsync
```csharp
[HttpDelete("{id:guid}")]
public async Task<ActionResult> DeleteAsync(Guid id)
```
**Gibt zurück:** `204 No Content` bei Erfolg

---

## Vollständige Endpunkt-Übersicht

| Methode | HTTP | Route | Rückgabetyp | Beschreibung |
|---------|------|-------|-------------|--------------|
| `ListAllAsync` | GET | `/Media` | `ActionResult<List<object>>` | Alle Medien auflisten |
| `GetMediaInfoAsync` | GET | `/Media/{id}` | `ActionResult<object>` | Medien-Metadaten |
| `GetMediaDataAsync` | GET | `/Media/{id}/data` | `ActionResult<IMediaData>` | **Base64-Daten** ⭐ |
| `UploadAsync` | POST | `/Media/upload` | `ActionResult<object>` | Medien hochladen |
| `DownloadAsync` | GET | `/Media/{id}/download` | `ActionResult` | Medien herunterladen |
| `DeleteAsync` | DELETE | `/Media/{id}` | `ActionResult` | Medien löschen |

---

## IMediaData - Die neue Dimension

### Was ist IMediaData?

`IMediaData` ist ein Data-Carrier, der **Metadaten + Base64-Payload** kombiniert:

```csharp
public interface IMediaData
{
    IMediaInfo Info { get; set; }           // Metadaten
    IntPtr? Pointer { get; }                 // GPU-Pointer (optional)
    string MimeType { get; }                 // MIME-Typ
    string Base64Data { get; set; }          // Base64-kodierter Payload
    bool OnGpu { get; }                      // Auf GPU?
}
```

### Implementierungen:

#### AudioData
```csharp
var audio = AudioC[id];
var audioData = new AudioData(audio);  // Optional: bits = 16 oder 32

// Eigenschaften:
// - Info: AudioInfo mit allen Metadaten
// - Base64Data: Base64-kodiertes WAV
// - MimeType: "audio/wav"
// - AudioDataFloats: Decodierte Sample-Daten (float[])
```

#### ImageData
```csharp
var image = ImageC[id];
var imageData = new ImageData(image);  // Optional: format = "png"

// Eigenschaften:
// - Info: ImageInfo mit allen Metadaten
// - Base64Data: Base64-kodiertes Bild
// - MimeType: "image/png"
// - Base64Image: Data-URL für HTML <img>
```

---

## Beispiel-Nutzung

### GET /Media/{id}/data

**Request:**
```bash
GET /Media/abc-123-def/data
```

**Response (Audio):**
```json
{
  "info": {
    "id": "abc-123-def",
    "name": "song.mp3",
    "filePath": "",
    "mediaType": "audio",
    "sampleRate": 44100,
    "channels": 2,
    "bitDepth": 16,
    "length": "1234567",
    "durationSeconds": 14.02,
    "createdAt": "2026-12-30T10:15:30.000Z"
  },
  "base64Data": "UklGRiQAAABXQVZFZm10IBAAAAABAAEARKwAAIhYAQACABAAZGF0YQAAAAA=",
  "mimeType": "audio/wav",
  "onGpu": false
}
```

**Response (Bild):**
```json
{
  "info": {
    "id": "xyz-789-uvw",
    "name": "photo.png",
    "filePath": "",
    "mediaType": "image",
    "width": 1920,
    "height": 1080,
    "channels": 4,
    "bitDepth": 32,
    "originalSizeMb": 6.19,
    "createdAt": "2026-12-30T11:30:45.000Z"
  },
  "base64Data": "iVBORw0KGgoAAAANSUhEUg...",
  "mimeType": "image/png",
  "onGpu": false
}
```

### JavaScript-Nutzung:
```javascript
// Metadaten abrufen
const info = await fetch('/Media/abc-123-def').then(r => r.json());

// Vollständige Daten mit Base64 abrufen
const data = await fetch('/Media/abc-123-def/data').then(r => r.json());

// Base64 in Blob konvertieren
const binaryString = atob(data.base64Data);
const bytes = new Uint8Array(binaryString.length);
for (let i = 0; i < binaryString.length; i++) {
    bytes[i] = binaryString.charCodeAt(i);
}
const blob = new Blob([bytes], { type: data.mimeType });

// Audio abspielen
const audioUrl = URL.createObjectURL(blob);
const audio = new Audio(audioUrl);
audio.play();
```

### C#-Nutzung:
```csharp
// Vollständige Daten abrufen
var response = await client.GetAsync($"/Media/{id}/data");
var mediaData = await response.Content.ReadFromJsonAsync<IMediaData>();

// Base64 dekodieren
var bytes = Convert.FromBase64String(mediaData.Base64Data);

// Als Datei speichern
await File.WriteAllBytesAsync($"output.{GetExtension(mediaData.MimeType)}", bytes);
```

---

## Warum IMediaData?

### Vorteile:

1. **Alles in einer Anfrage:** Metadaten + Payload
2. **Base64-kodiert:** Einfache Übertragung über HTTP
3. **GPU-Support:** Pointer für GPU-Daten
4. **MIME-Typ:** Korrekte Content-Type-Angabe
5. **Flexibel:** Audio und Bild mit gleicher Schnittstelle

### Vergleich:

**Ohne IMediaData (2 Requests):**
```bash
GET /Media/abc-123-def          # Metadaten
GET /Media/abc-123-def/download # Binäre Datei
```

**Mit IMediaData (1 Request):**
```bash
GET /Media/abc-123-def/data     # Metadaten + Base64
```

---

## MediaHandling-Klassen im Überblick

### Info-Klassen (Metadaten)
- `AudioInfo(AudioObj)` - Audio-Metadaten
- `ImageInfo(ImageObj)` - Bild-Metadaten

### Data-Klassen (Metadaten + Payload)
- `AudioData(AudioObj, int bits = 16)` - Audio mit Base64-WAV
- `ImageData(ImageObj, string format = "png")` - Bild mit Base64

### Interface
- `IMediaData` - Gemeinsame Schnittstelle für beide

---

## Finale Methodensignaturen

```csharp
// Alle Medien auflisten
Task<ActionResult<List<object>>> ListAllAsync(string? type)

// Medien-Metadaten
Task<ActionResult<object>> GetMediaInfoAsync(Guid id)

// Medien-Daten (Base64) ⭐ NEU
Task<ActionResult<IMediaData>> GetMediaDataAsync(Guid id)

// Medien hochladen
Task<ActionResult<object>> UploadAsync(IFormFile file)

// Medien herunterladen
Task<ActionResult> DownloadAsync(Guid id, string format, int? bitrate)

// Medien löschen
Task<ActionResult> DeleteAsync(Guid id)
```

---

## Dateien

```
BAML/
├── BAML.Api/
│   └── Controllers/
│       └── MediaController.cs          ← Finale Implementierung
├── BAML.Shared/
│   └── Docs/
│       ├── MEDIA_API.md                 ← Vollständige API-Referenz
│       └── DOWNLOAD_FORMATS.md          ← Download-Formate
└── IMPLEMENTATION_SUMMARY.md
```

---

**Status:** ✅ Komplett mit allen generischen Typen und IMediaData-Endpunkt  
**Version:** 3.0.0  
**Datum:** 30. Dezember 2026
