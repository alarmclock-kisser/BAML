# BAML Features

**Bio-Acoustics Machine Learning** - Feature-Übersicht

## 🎯 Hauptfeatures

### 1. SignalR Logging
Echtzeit-Logging-System mit Web-Sidebar.

**Dokumentation:** [SIGNALR_LOGGING.md](SIGNALR_LOGGING.md)

**Features:**
- API und Frontend Logs
- Auto-Scroll
- Copy to Clipboard
- Word Wrap
- Connection Status

---

### 2. Media Handling
Audio- und Bild-Verwaltung mit Import/Export.

**Features:**
- Audio-Upload (WAV, MP3, FLAC, OGG)
- Image-Upload (PNG, JPG, BMP, GIF, TIFF)
- MP3-Export mit LAME
- Metadaten-Verwaltung
- Collection-basierte Organisation

**Verwendung:**
```csharp
// Audio importieren
await AudioCollection.ImportAudioAsync(filePath);

// MP3 exportieren
var mp3Bytes = await audioInfo.GetMp3BytesAsync(LAMEPreset.V0);
```

---

### 3. ONNX Model Management
Model-Loading und -Verwaltung mit DirectML.

**Features:**
- Repository-Discovery
- Model-Loading (DirectML/CPU)
- Session-Management
- Tokenizer-Integration
- Model-Unloading

**Verwendung:**
```csharp
// Model laden
var result = await onnxModelStore.LoadRepositoryAsync("birdnet-v3");

// Inferenz ausführen
var outputs = await session.RunAsync(null, inputs);
```

---

### 4. Audio Feature Extraction
Audio-Processing mit MFCC, Mel-Spektrogrammen.

**Features:**
- Radix-2 FFT
- Hann Window
- STFT (Short-Time Fourier Transform)
- Mel Filterbank
- DCT-II für MFCC
- Konfigurierbare Parameter

**Verwendung:**
```csharp
var processor = new AudioProcessor();
var features = processor.ExtractLogMel(samples, sampleRate, 128, 2048, 512);
```

---

### 5. Blazor WebApp
Modernes Web-Frontend mit MudBlazor.

**Features:**
- Material Design UI
- Responsive Layout
- Dark/Light Theme
- Real-time Updates
- File Upload
- Model Management
- Inference Interface

**Seiten:**
- **Home**: Dashboard
- **Media Library**: Audio/Image Verwaltung
- **ONNX Models**: Model Repository Management
- **Inference**: Audio Feature Extraction
- **Devices**: ONNX Execution Devices

---

### 6. API Client Library
Typisierter Client für die BAML REST API.

**Features:**
- Alle API-Endpoints
- Error Handling
- Logging Integration
- Async/Await Support
- Multipart Upload

**Verwendung:**
```csharp
var client = new ApiClient(config, logger);
var repos = await client.ListRepositoriesAsync();
var result = await client.RunAudioInferenceAsync(audioId, ...);
```

---

## 🔧 Konfiguration

### appsettings.json (API)
```json
{
  "OnnxModelsDirectory": "C:\\Models\\ONNX",
  "RoFMLogger": {
    "MaxRepositoryLogFiles": 10
  }
}
```

### appsettings.json (WebApp)
```json
{
  "BamlApi": {
    "BaseUrl": "http://localhost:8431",
    "LogLevel": 5
  }
}
```

---

## 📊 Performance

### ONNX Runtime
- **DirectML**: GPU-Beschleunigung
- **CPU Fallback**: Für Systeme ohne GPU
- **Session Pooling**: Wiederverwendung von Sessions

### Audio Processing
- **Optimierte Algorithmen**: C# statt NumSharp
- **Memory Efficiency**: Span-basierte Operationen
- **Batch Processing**: Mehrere Dateien parallel

### Logging
- **Asynchron**: SignalR für Echtzeit
- **Rolling Files**: Automatische Rotation
- **Memory Buffer**: In-Memory für schnelle Queries

---

## 🔗 Verwandte Dokumentation

- [Architecture](../Architecture/README.md)
- [API Documentation](../API/README.md)
- [Development](../Development/README.md)
- [User Guides](../User-Guides/README.md)

---

**Letzte Aktualisierung:** 31. Dezember 2026