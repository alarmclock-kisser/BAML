# MediaController - Finale Implementierung mit korrekten DTO-Typen

## ✅ Alle Endpunkte mit den richtigen Data Transfer Objects

### 1. ListAllAsync
```csharp
[HttpGet]
public async Task<ActionResult<List<IMediaInfo>>> ListAllAsync([FromQuery] string? type = null)
```
**Gibt zurück:** `List<IMediaInfo>` (Array von AudioInfo/ImageInfo)

---

### 2. GetMediaInfoAsync
```csharp
[HttpGet("{id:guid}")]
public async Task<ActionResult<IMediaInfo>> GetMediaInfoAsync(Guid id)
```
**Gibt zurück:** `IMediaInfo` (AudioInfo oder ImageInfo)

---

### 3. GetMediaDataAsync
```csharp
[HttpGet("{id:guid}/data")]
public async Task<ActionResult<IMediaData>> GetMediaDataAsync(Guid id)
```
**Gibt zurück:** `IMediaData` (AudioData oder ImageData mit Base64-Payload)

---

### 4. UploadAsync
```csharp
[HttpPost("upload")]
public async Task<ActionResult<IMediaInfo>> UploadAsync(IFormFile file)
```
**Gibt zurück:** `IMediaInfo` (AudioInfo oder ImageInfo nach Erfolg)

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

---

### 6. DeleteAsync
```csharp
[HttpDelete("{id:guid}")]
public async Task<ActionResult> DeleteAsync(Guid id)
```
**Gibt zurück:** `204 No Content` bei Erfolg

---

## DTO-Klassen aus MediaHandling

### IMediaInfo (Interface)
```csharp
public interface IMediaInfo
{
    Guid Id { get; set; }
    DateTime CreatedAt { get; set; }
    string Name { get; set; }
    string FilePath { get; set; }
    string MediaType { get; set; }
    IntPtr? Pointer { get; set; }
    bool OnGpu { get; }
}
```

### AudioInfo : IMediaInfo
```csharp
public class AudioInfo : IMediaInfo
{
    public AudioInfo(AudioObj audioObj) { /* ... */ }
    
    // Audio-spezifische Eigenschaften:
    public int SampleRate { get; set; }
    public int Channels { get; set; }
    public int BitDepth { get; set; }
    public string Length { get; set; }
    public double DurationSeconds { get; set; }
    public int ChunkSize { get; set; }
    public double Overlap { get; set; }
}
```

### ImageInfo : IMediaInfo
```csharp
public class ImageInfo : IMediaInfo
{
    public ImageInfo(ImageObj imageObj) { /* ... */ }
    
    // Bild-spezifische Eigenschaften:
    public int Width { get; set; }
    public int Height { get; set; }
    public int Channels { get; set; }
    public int BitDepth { get; set; }
    public double OriginalSizeMb { get; set; }
    public string Meta { get; set; }
}
```

### IMediaData (Interface)
```csharp
public interface IMediaData
{
    IMediaInfo Info { get; set; }
    IntPtr? Pointer { get; }
    string MimeType { get; }
    string Base64Data { get; set; }
    bool OnGpu { get; }
}
```

### AudioData : IMediaData
```csharp
public class AudioData : IMediaData
{
    public AudioData(AudioObj audioObj, int bits = 16) { /* ... */ }
    
    // Audio-spezifische Daten:
    public float[] AudioDataFloats { get; set; }
    public float[][] AudioDataFloatChunks { get; set; }
    public int ChunkSize { get; }
    public double DataSizeMb { get; }
}
```

### ImageData : IMediaData
```csharp
public class ImageData : IMediaData
{
    public ImageData(ImageObj imageObj, string format = "png") { /* ... */ }
    
    // Bild-spezifische Daten:
    public string Base64Image { get; }  // Data-URL für HTML <img>
    public double DataSizeMb { get; }
}
```

---

## Vollständige Endpunkt-Übersicht

| Methode | HTTP | Route | Rückgabetyp | Beschreibung |
|---------|------|-------|-------------|--------------|
| `ListAllAsync` | GET | `/Media` | `List<IMediaInfo>` | Alle Medien auflisten |
| `GetMediaInfoAsync` | GET | `/Media/{id}` | `IMediaInfo` | Medien-Metadaten |
| `GetMediaDataAsync` | GET | `/Media/{id}/data` | `IMediaData` | Base64-Daten + Metadaten |
| `UploadAsync` | POST | `/Media/upload` | `IMediaInfo` | Medien hochladen |
| `DownloadAsync` | GET | `/Media/{id}/download` | `FileResult` | Medien herunterladen |
| `DeleteAsync` | DELETE | `/Media/{id}` | `204 No Content` | Medien löschen |

---

## Typ-Sicherheit

### ❌ Falsch (vorher):
```csharp
Task<ActionResult<object>>           // Zu allgemein
Task<ActionResult<List<object>>>     // Zu allgemein
```

### ✅ Richtig (jetzt):
```csharp
Task<ActionResult<IMediaInfo>>              // Interface für beide Typen
Task<ActionResult<List<IMediaInfo>>>        // Liste von Interfaces
Task<ActionResult<IMediaData>>              // Interface für Data-Carrier
```

---

## Beispiel-Antworten

### GET /Media → `List<IMediaInfo>`
```json
[
  {
    "id": "abc-123-def",
    "name": "song.mp3",
    "mediaType": "audio",
    "sampleRate": 44100,
    "channels": 2,
    "bitDepth": 16,
    "length": "1234567",
    "durationSeconds": 14.02,
    "createdAt": "2026-12-30T10:15:30.000Z"
  },
  {
    "id": "xyz-789-uvw",
    "name": "photo.png",
    "mediaType": "image",
    "width": 1920,
    "height": 1080,
    "channels": 4,
    "bitDepth": 32,
    "originalSizeMb": 6.19,
    "createdAt": "2026-12-30T11:30:45.000Z"
  }
]
```

### GET /Media/{id} → `IMediaInfo`
```json
{
  "id": "abc-123-def",
  "name": "song.mp3",
  "mediaType": "audio",
  "sampleRate": 44100,
  "channels": 2,
  "bitDepth": 16,
  "length": "1234567",
  "durationSeconds": 14.02,
  "createdAt": "2026-12-30T10:15:30.000Z"
}
```

### GET /Media/{id}/data → `IMediaData`
```json
{
  "info": {
    "id": "abc-123-def",
    "name": "song.mp3",
    "mediaType": "audio",
    ...
  },
  "base64Data": "UklGRiQAAABXQVZFZm10IBAAAAABAAEARKwAAIhYAQACABAAZGF0YQAAAAA=",
  "mimeType": "audio/wav",
  "onGpu": false
}
```

---

## MediaHandling-Methoden

### Konstruktoren für DTOs:

```csharp
// AudioInfo aus AudioObj
var audioInfo = new AudioInfo(audioObj);

// ImageInfo aus ImageObj
var imageInfo = new ImageInfo(imageObj);

// AudioData aus AudioObj (mit optionaler Bit-Tiefe)
var audioData = new AudioData(audioObj, bits: 16);

// ImageData aus ImageObj (mit optionalem Format)
var imageData = new ImageData(imageObj, format: "png");
```

---

## Finale Methodensignaturen

```csharp
// Alle Medien auflisten
Task<ActionResult<List<IMediaInfo>>> ListAllAsync(string? type)

// Medien-Metadaten
Task<ActionResult<IMediaInfo>> GetMediaInfoAsync(Guid id)

// Medien-Daten (Base64)
Task<ActionResult<IMediaData>> GetMediaDataAsync(Guid id)

// Medien hochladen
Task<ActionResult<IMediaInfo>> UploadAsync(IFormFile file)

// Medien herunterladen
Task<ActionResult> DownloadAsync(Guid id, string format, int? bitrate)

// Medien löschen
Task<ActionResult> DeleteAsync(Guid id)
```

---

## Vorteile der korrekten Typisierung

1. ✅ **Typsicherheit:** Kompilierzeit-Prüfung
2. ✅ **IntelliSense:** Bessere IDE-Unterstützung
3. ✅ **OpenAPI:** Korrekte Schemas in der Dokumentation
4. ✅ **Wartbarkeit:** Klarer, was zurückgegeben wird
5. ✅ **Polymorphie:** `IMediaInfo` und `IMediaData` für beide Medientypen

---

**Status:** ✅ Alle Endpunkte mit korrekten DTO-Typen  
**Version:** 3.1.0  
**Datum:** 30. Dezember 2026
