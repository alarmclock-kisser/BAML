# BAML Media API Documentation

Vollständige REST API-Dokumentation für die Audio- und Bild-Medienverwaltung über den `MediaController`.

## Übersicht

Die Media API bietet eine einheitliche Schnittstelle für das Hochladen, Herunterladen, Auflisten und Löschen von Audio- und Bild-Objekten. Der Medientyp wird automatisch basierend auf der Dateierweiterung erkannt.

**Basis-URL:** `/Media`

**Alle Endpunkte sind:**
- ✅ Vollständig asynchron (`async/await`)
- ✅ Mit Try-Catch-Fehlerbehandlung
- ✅ mit `Async`-Postfix in Methodennamen
- ✅ Vollständig in OpenAPI/Scalar dokumentiert

---

## Endpunkte

### 1. Alle Medien auflisten

**Endpunkt:** `GET /Media`  
**Methode:** `ListAllAsync()` → `Task<ActionResult>`  
**Beschreibung:** Gibt Metadaten für alle Medienobjekte zurück (Audio und Bilder kombiniert).

**Query-Parameter:**
- `type` (optional): Filter nach `"audio"` oder `"image"`. Leer lassen für alle Medien.

**Beispiele:**
```bash
# Alle Medien
GET /Media

# Nur Audio
GET /Media?type=audio

# Nur Bilder
GET /Media?type=image
```

**Antwort:** `200 OK`

```json
[
  {
    "id": "3f2504e0-4f89-11d3-9a0c-0305e82c3301",
    "name": "sample_audio.mp3",
    "filePath": "C:\\path\\to\\audio.mp3",
    "mediaType": "audio",
    "sampleRate": 44100,
    "channels": 2,
    "bitDepth": 16,
    "length": "1234567",
    "durationSeconds": 14.02,
    "createdAt": "2026-12-30T10:15:30.000Z"
  },
  {
    "id": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
    "name": "sample_image.png",
    "filePath": "C:\\path\\to\\image.png",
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

**Fehlerbehandlung:**
- `500 Internal Server Error` - Bei unerwarteten Fehlern beim Auflisten

---

### 2. Medien-Informationen abrufen

**Endpunkt:** `GET /Media/{id}`  
**Methode:** `GetMediaInfoAsync()` → `Task<ActionResult>`  
**Beschreibung:** Ruft detaillierte Metadaten für ein spezifisches Medienobjekt ab.

**Parameter:**
- `id` (Pfad, erforderlich): Eindeutige Kennung (GUID) des Medienobjekts

**Beispiele:**
```bash
GET /Media/3f2504e0-4f89-11d3-9a0c-0305e82c3301
GET /Media/7c9e6679-7425-40de-944b-e07fc1f90ae7
```

**Antwort:** `200 OK`

Für Audio:
```json
{
  "id": "3f2504e0-4f89-11d3-9a0c-0305e82c3301",
  "name": "sample_audio.mp3",
  "filePath": "C:\\path\\to\\audio.mp3",
  "mediaType": "audio",
  "sampleRate": 44100,
  "channels": 2,
  "bitDepth": 16,
  "length": "1234567",
  "durationSeconds": 14.02,
  "createdAt": "2026-12-30T10:15:30.000Z"
}
```

Für Bild:
```json
{
  "id": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "name": "sample_image.png",
  "filePath": "C:\\path\\to\\image.png",
  "mediaType": "image",
  "width": 1920,
  "height": 1080,
  "channels": 4,
  "bitDepth": 32,
  "originalSizeMb": 6.19,
  "createdAt": "2026-12-30T11:30:45.000Z"
}
```

**Fehlerbehandlung:**
- `404 Not Found` - Wenn das Medienobjekt nicht existiert
- `500 Internal Server Error` - Bei unerwarteten Fehlern

---

### 3. Medien hochladen (Vereinheitlicht)

**Endpunkt:** `POST /Media/upload`  
**Methode:** `UploadAsync()` → `Task<ActionResult>`  
**Beschreibung:** Lädt eine Mediendatei hoch. Der Medientyp (Audio oder Bild) wird **automatisch** basierend auf der Dateierweiterung erkannt.

**Unterstützte Formate:**

*Audio:*
- `.wav` - Waveform Audio
- `.mp3` - MPEG Audio Layer III
- `.flac` - Free Lossless Audio Codec
- `.ogg` - Ogg Vorbis

*Bilder:*
- `.png` - Portable Network Graphics
- `.jpg`, `.jpeg` - Joint Photographic Experts Group
- `.bmp` - Windows Bitmap
- `.gif` - Graphics Interchange Format
- `.tiff`, `.tif` - Tagged Image File Format

**Anfrage:**
- Content-Type: `multipart/form-data`
- Body: `file` (form-data Feld) - Die hochzuladende Mediendatei

**Beispiel mit cURL:**
```bash
# Audio hochladen
curl -X POST https://localhost:5001/Media/upload \
  -H "Content-Type: multipart/form-data" \
  -F "file=@/path/to/song.mp3"

# Bild hochladen
curl -X POST https://localhost:5001/Media/upload \
  -H "Content-Type: multipart/form-data" \
  -F "file=@/path/to/photo.png"
```

**Beispiel mit JavaScript/Fetch:**
```javascript
const formData = new FormData();
formData.append('file', fileInput.files[0]);

const response = await fetch('/Media/upload', {
  method: 'POST',
  body: formData
});

const result = await response.json();
console.log('Uploaded media ID:', result.id);
console.log('Media type:', result.mediaType); // "audio" oder "image"
```

**Beispiel mit C# HttpClient:**
```csharp
using var client = new HttpClient();
using var form = new MultipartFormDataContent();
using var fileContent = new StreamContent(fileStream);

form.Add(fileContent, "file", "myfile.mp3");

var response = await client.PostAsync("/Media/upload", form);
response.EnsureSuccessStatusCode();

var result = await response.Content.ReadFromJsonAsync<MediaInfo>();
```

**Antwort:** `201 Created`

Für Audio:
```json
{
  "id": "5a87b8f9-2b1c-4d6e-9f3a-8c5e7d2b4a1c",
  "name": "uploaded_song.mp3",
  "filePath": "C:\\Users\\marce\\AppData\\Local\\Temp\\uploaded_song.mp3",
  "mediaType": "audio",
  "sampleRate": 44100,
  "channels": 2,
  "bitDepth": 16,
  "length": "2345678",
  "durationSeconds": 26.65,
  "createdAt": "2026-12-30T14:22:15.000Z"
}
```

Für Bild:
```json
{
  "id": "9b2d4f8a-1c6e-4a3b-8d7f-2e5c9a4b6f8d",
  "name": "uploaded_photo.png",
  "filePath": "C:\\Users\\marce\\AppData\\Local\\Temp\\uploaded_photo.png",
  "mediaType": "image",
  "width": 3840,
  "height": 2160,
  "channels": 4,
  "bitDepth": 32,
  "originalSizeMb": 24.78,
  "createdAt": "2026-12-30T15:45:20.000Z"
}
```

**Fehlerbehandlung:**
- `400 Bad Request` - Keine Datei bereitgestellt
- `400 Bad Request` - Nicht unterstützter Dateityp
- `400 Bad Request` - Dekodierung fehlgeschlagen
- `500 Internal Server Error` - Unerwartete Fehler beim Upload

---

### 4. Medien herunterladen

**Endpunkt:** `GET /Media/{id}/download`  
**Methode:** `DownloadAsync()` → `Task<ActionResult>`  
**Beschreibung:** Lädt ein Medienobjekt herunter.

**Parameter:**
- `id` (Pfad, erforderlich): Eindeutige Kennung (GUID) des Medienobjekts
- `format` (Query, optional): Ausgabeformat für Bilder (`png`, `jpg`, `bmp`). Wird bei Audio ignoriert. Standard: `png`

**Beispiele:**
```bash
# Audio herunterladen (immer als WAV)
curl -X GET https://localhost:5001/Media/3f2504e0-4f89-11d3-9a0c-0305e82c3301/download \
  -o downloaded_audio.wav

# Bild als PNG herunterladen (Standard)
curl -X GET https://localhost:5001/Media/7c9e6679-7425-40de-944b-e07fc1f90ae7/download \
  -o downloaded_image.png

# Bild als JPG herunterladen
curl -X GET "https://localhost:5001/Media/7c9e6679-7425-40de-944b-e07fc1f90ae7/download?format=jpg" \
  -o downloaded_image.jpg

# Bild als BMP herunterladen
curl -X GET "https://localhost:5001/Media/7c9e6679-7425-40de-944b-e07fc1f90ae7/download?format=bmp" \
  -o downloaded_image.bmp
```

**Beispiel mit JavaScript:**
```javascript
// Audio herunterladen
const audioResponse = await fetch('/Media/abc-123-def/download');
const audioBlob = await audioResponse.blob();
const audioUrl = URL.createObjectURL(audioBlob);

// Bild als JPG herunterladen
const imageResponse = await fetch('/Media/xyz-789-uvw/download?format=jpg');
const imageBlob = await imageResponse.blob();
const imageUrl = URL.createObjectURL(imageBlob);
```

**Antwort für Audio:** `200 OK`
- Content-Type: `audio/wav`
- Content-Disposition: `attachment; filename="{name}.wav"`
- Body: Binäre WAV-Daten (16-bit PCM)

**Antwort für Bild:** `200 OK`
- Content-Type: `image/{format}` (z.B. `image/png`)
- Content-Disposition: `attachment; filename="{name}.{format}"`
- Body: Binäre Bilddaten

**Fehlerbehandlung:**
- `404 Not Found` - Medienobjekt existiert nicht
- `400 Bad Request` - Kodierung fehlgeschlagen
- `500 Internal Server Error` - Unerwartete Fehler beim Download

---

### 5. Medien löschen

**Endpunkt:** `DELETE /Media/{id}`  
**Methode:** `DeleteAsync()` → `Task<ActionResult>`  
**Beschreibung:** Löscht ein Medienobjekt aus der Collection und gibt seine Ressourcen frei.

**Parameter:**
- `id` (Pfad, erforderlich): Eindeutige Kennung (GUID) des zu löschenden Medienobjekts

**Beispiel:**
```bash
curl -X DELETE https://localhost:5001/Media/3f2504e0-4f89-11d3-9a0c-0305e82c3301
```

**Beispiel mit JavaScript:**
```javascript
const response = await fetch('/Media/abc-123-def', {
  method: 'DELETE'
});

if (response.status === 204) {
  console.log('Media deleted successfully');
} else {
  console.error('Failed to delete media');
}
```

**Antwort:** `204 No Content` bei erfolgreicher Löschung  
**Fehlerbehandlung:**
- `404 Not Found` - Wenn das Medienobjekt nicht existiert
- `500 Internal Server Error` - Unerwartete Fehler beim Löschen

---

## Automatischer Medientyp-Erkennungsmechanismus

Der Upload-Endpunkt erkennt automatisch den Medientyp basierend auf der Dateierweiterung:

```csharp
private static readonly HashSet<string> AudioExtensions = new(StringComparer.OrdinalIgnoreCase)
{
    ".wav", ".mp3", ".flac", ".ogg"
};

private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
{
    ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tiff", ".tif"
};
```

**Ablauf:**
1. Datei-Endendung wird extrahiert: `Path.GetExtension(file.FileName)`
2. Prüfung gegen Audio- und Bild-Endungen (case-insensitive)
3. Bei Übereinstimmung: Import in entsprechende Collection
4. Bei Keine Übereinstimmung: `400 Bad Request` mit Liste unterstützter Formate

---

## Asynchrone Programmierung & Fehlerbehandlung

### Alle Endpunkte sind async

Jede Methode folgt diesem Pattern:

```csharp
public async Task<IActionResult> MethodNameAsync(parameters)
{
    try
    {
        // Logging
        _logger.LogInformation("Operation started");
        
        // Async-Operationen
        var result = await SomeAsyncOperation();
        
        // Erfolgsantwort
        return Ok(result);
    }
    catch (Exception ex)
    {
        // Fehler-Logging
        _logger.LogError(ex, "Error description");
        
        // Fehlerantwort
        return StatusCode(StatusCodes.Status500InternalServerError, 
            $"Error: {ex.Message}");
    }
}
```

### Try-Catch-Strategie

- **Alle Endpunkte** sind in Try-Catch-Blöcke eingebettet
- **Fehler werden geloggt** mit vollständigen Stack-Traces
- **Benutzerfreundliche Fehlermeldungen** ohne interne Details
- **Appropriate HTTP-Statuscodes** für jeden-Fehlerfall

### Logging-Pattern

```csharp
// Erfolg
_logger.LogInformation("Successfully completed operation: {Id}", id);

// Warnung (erwartete Fehler)
_logger.LogWarning("Resource not found: {Id}", id);

// Fehler (unerwartete Ausnahmen)
_logger.LogError(ex, "Unexpected error in operation");
```

---

## OpenAPI / Scalar Dokumentation

Die API generiert automatisch OpenAPI-Dokumentation und bietet eine Scalar-Benutzeroberfläche für interaktives Testen.

**Zugriffspunkte:**
- **OpenAPI JSON:** `https://localhost:5001/openapi/v1.json`
- **Scalar UI:** `https://localhost:5001/scalar`

Alle Endpunkte enthalten:
- Vollständige Anforderungs-/Antwort-Schemas
- HTTP-Statuscodes
- Parameterbeschreibungen
- Beispielanfragen
- Interaktive Test-Oberfläche

---

## Fehlerbehandlung - Übersicht

| Status-Code | Bedeutung | Verwendung |
|-------------|-----------|------------|
| `200 OK` | Anfrage erfolgreich | GET-Operationen |
| `201 Created` | Ressource erfolgreich erstellt | POST /Media/upload |
| `204 No Content` | Ressource erfolgreich gelöscht | DELETE |
| `400 Bad Request` | Ungültige Eingabe | Validierungsfehler, Decode-Fehler |
| `404 Not Found` | Ressource existiert nicht | Nicht existente IDs |
| `500 Internal Server Error` | Server-Fehler | Unerwartete Ausnahmen |

**Fehlerantwort-Format:**
```json
"Error description: Detailed error message"
```

---

## Implementierungshinweise

### Dependencies

Diese API verwendet folgende NuGet-Pakete:
- **alarmclock-kisser.MediaHandling** (v1.4.0): Core Medien-Verwaltung
  - `AudioCollection`: Thread-sichere Audio-Sammlung mit Import/Export/Aufnahme
  - `ImageCollection`: Thread-sichere Bild-Sammlung mit Load/Export/Cleanup
  - `AudioObj` / `ImageObj`: Einzelne Medienobjekt-Implementierungen

### Medienverarbeitung

**Audio:**
- **Unterstützte Formate:** WAV, MP3, FLAC, OGG (via NAudio)
- **Export-Format:** Immer WAV (16-bit PCM) für Downloads
- **Kodierung:** Verwendet eingebaute `GetWavBytes()`-Methode für In-Memory-Kodierung
- **Threadsicherheit:** Alle Operationen sind asynchron und threadsicher

**Bilder:**
- **Unterstützte Formate:** PNG, JPG, BMP, GIF, TIFF (via GDI+)
- **Export-Formate:** Konfigurierbar über Query-Parameter (`png`, `jpg`, `bmp`)
- **Kodierung:** Verwendet `GetImageStreamAsync()` für effizientes Streaming
- **Pixelformat:** 32-bit ARGB (8 Bits pro Kanal)
- **Speicherverwaltung:** Automatische Bereinigung über `MaxImages`-Einstellung

### Temporäre Dateien

Hochgeladene Dateien werden vorübergehend im System-Temp-Verzeichnis gespeichert, bevor sie in die Collection importiert werden. Die Bibliothek verwaltet den Dateilebenszyklus intern.

---

## Methodennamen-Konvention

Alle Endpunkt-Methoden folgen der `Async`-Postfix-Konvention mit explizitem `Task<ActionResult>` Rückgabetyp:

| Methode | Rückgabetyp | Beschreibung |
|---------|-------------|--------------|
| `ListAllAsync()` | `Task<ActionResult>` | Alle Medien auflisten |
| `GetMediaInfoAsync(Guid id)` | `Task<ActionResult>` | Medien-Info abrufen |
| `UploadAsync(IFormFile file)` | `Task<ActionResult>` | Medien hochladen |
| `DownloadAsync(Guid id, string format)` | `Task<ActionResult>` | Medien herunterladen |
| `DeleteAsync(Guid id)` | `Task<ActionResult>` | Medien löschen |

**Vorteile:**
- ✅ Eindeutige Identifikation asynchroner Methoden
- ✅ Konsistenz mit .NET-Best-Practices
- ✅ Leichtere Code-Navigation
- ✅ Besseres Intellisense-Erlebnis
- ✅ Expliziter `ActionResult`-Rückgabetyp für ASP.NET Core

---

## Beispielarbeitsabläufe

### Vereinfachter Upload/Download-Zyklus

1. **Medien hochladen (automatische Erkennung):**
   ```bash
   POST /Media/upload
   Content-Type: multipart/form-data
   
   file=@mysong.mp3
   ```
   
   Antwort: `201 Created` mit `id: "abc-123-def"` und `mediaType: "audio"`

2. **Alle Medien auflisten:**
   ```bash
   GET /Media
   ```
   
   Antwort: Array inkl. neu hochgeladenem Audio

3. **Nur Audio auflisten:**
   ```bash
   GET /Media?type=audio
   ```

4. **Bestimmte Medien-Info abrufen:**
   ```bash
   GET /Media/abc-123-def
   ```
   
   Antwort: Detaillierte Metadaten

5. **Medien herunterladen:**
   ```bash
   GET /Media/abc-123-def/download
   ```
   
   Antwort: Binäre WAV-Datei

6. **Medien löschen:**
   ```bash
   DELETE /Media/abc-123-def
   ```
   
   Antwort: `204 No Content`

---

## Vorteile der vereinten API

### ✅ Vorzüge

1. **Einheitlicher Upload-Endpunkt:** Ein einziger Endpunkt für alle Medientypen
2. **Automatische Erkennung:** Kein manuelles Angeben des Medientyps erforderlich
3. **Vereinfachte Client-Integration:** Weniger Code, einfachere API-Nutzung
4. **Konsistente Schnittstelle:** Gleiche Muster für Audio und Bild
5. **Wartbarkeit:** Zentrale Logik für Medienverwaltung
6. **Robuste Fehlerbehandlung:** Alle Endpunkte mit Try-Catch
7. **Asynchrone Natur:** Non-blocking I/O für bessere Skalierbarkeit

---

## Best Practices

1. **Dateigrößenlimits:** Konfigurieren Sie appropriate Limits in `appsettings.json` oder Kestrel-Einstellungen
2. **Formatvalidierung:** Wird jetzt automatisch durch Endungserkennung gemacht
3. **Speicherverwaltung:** Verwenden Sie `MaxImages`-Einstellung, um Speicheraulauf zu verhindern
4. **Asynchrone Operationen:** Alle Endpunkte sind vollständig async - verwenden Sie appropriate Timeouts
5. **Fehlerbehandlung:** Implementieren Sie clientseitige Retry-Logik für temporäre Fehler
6. **Sicherheit:** Fügen Sie Authentifizierungs-/Autorisierungs-Middleware bei Bedarf hinzu
7. **Ratenbegrenzung:** Erwägen Sie Ratenbegrenzung für öffentliche Bereitstellungen
8. **Logging:** Überwachen Sie Log-Dateien für Debugging und Monitoring

---

## Verwandte Dokumentation

- [alarmclock-kisser.MediaHandling NuGet-Paket](https://www.nuget.org/packages/alarmclock-kisser.MediaHandling)
- [ASP.NET Core OpenAPI-Dokumentation](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/aspnet-core-openapi-documentation)
- [Scalar API-Referenz](https://github.com/scalar/scalar)
- [.NET 10 Release Notes](https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-10)
- [OpenAPI Decorator Reference](./OPENAPI_DECORATORS.md)

---

**API-Version:** 2.1.0 (Vereinigte Medien-API mit Async-Patterns)  
**Zuletzt aktualisiert:** 30. Dezember 2026  
**Ziel-Framework:** .NET 10.0-windows  
**Lizenz:** Siehe Projekt-LICENSE-Datei