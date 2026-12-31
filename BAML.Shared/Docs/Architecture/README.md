# BAML Architecture

**Bio-Acoustics Machine Learning** - System-Architektur

## 🏗️ Überblick

BAML ist eine plattformübergreifende Lösung für Bio-Akusik-Machine-Learning-Anwendungen mit:
- **REST API** für Media-Handling und ONNX-Inference
- **Blazor WebApp** für Browser-basierte Interaktion
- **SignalR** für Echtzeit-Logging
- **ONNX Runtime** mit DirectML-Support

## 📦 Hauptkomponenten

```
BAML/
├── BAML.Api/              # REST API (ASP.NET Core)
├── BAML.WebApp/           # Blazor WebAssembly Frontend
├── BAML.Client/           # API Client Library
├── BAML.Runtime/          # Core Runtime & Services
├── BAML.Core/             # Audio Processing
└── BAML.Shared/           # Shared DTOs, Hubs, Models
```

## 🔄 Datenfluss

```
┌─────────────┐
│   Browser   │
│  (WebApp)   │
└──────┬──────┘
       │ HTTP/SignalR
       ▼
┌─────────────┐
│   BAML.Api  │
│  (REST +    │
│   SignalR)  │
└──────┬──────┘
       │
       ├──────────────┬──────────────┐
       ▼              ▼              ▼
┌──────────┐  ┌──────────┐  ┌──────────┐
│  Media   │  │  ONNX    │  │  Audio   │
│Handling  │  │ Models   │  │Inference │
└──────────┘  └──────────┘  └──────────┘
```

## 🗂️ Projektkarten

### BAML.Api
- **Zweck**: REST API Endpoints
- **Port**: 8431 (HTTP), 18431 (HTTPS)
- **Features**:
  - Media-Upload/Export
  - ONNX Model Management
  - Audio Inference
  - SignalR LogHub

### BAML.WebApp
- **Zweck**: Browser-Frontend
- **Port**: 8432 (HTTP), 18432 (HTTPS)
- **Features**:
  - MudBlazor UI
  - Echtzeit-Logs via SignalR
  - Media-Verwaltung
  - Model-Management
  - Inference-Interface

### BAML.Client
- **Zweck**: API Client Library
- **Verwendung**: Von WebApp und anderen Clients
- **Features**:
  - Typisierte API-Methoden
  - Error Handling
  - Logging Integration

### BAML.Runtime
- **Zweck**: Core Business Logic
- **Enthält**:
  - OnnxModelStore
  - DirectMlService
  - TokenizerService
  - AudioObjOnnxAdapter

### BAML.Core
- **Zweck**: Audio Processing
- **Enthält**:
  - AudioProcessor
  - Feature Extraction
  - FFT/MFCC Berechnung

### BAML.Shared
- **Zweck**: Gemeinsame Typen
- **Enthält**:
  - DTOs
  - SignalR Hubs
  - Models
  - Documentation

## 🔌 Schnittstellen

### REST API
- **Base URL**: `http://localhost:8431`
- **Documentation**: `/scalar` (Scalar UI)
- **OpenAPI**: `/openapi/v1.json`

### SignalR
- **Hub**: `/hubs/log`
- **Events**: `LogWritten`
- **Verwendung**: Echtzeit-Logging

### Media Handling
- **Package**: `alarmclock-kisser.MediaHandling`
- **Typen**: `IMediaInfo`, `IMediaData`, `AudioInfo`, `ImageInfo`

## 🗄️ Datenverarbeitung

### Audio Pipeline
```
Audio File → AudioCollection → AudioProcessor → Features → ONNX Model
```

### Model Loading
```
Repository → OnnxModelStore → InferenceSession → DirectML Execution
```

### Logging Pipeline
```
RoFMLogger → LogBroadcaster → SignalR → WebApp Sidebar
```

## 🔐 Sicherheit

- **HTTPS**: Konfigurierbar in launchSettings.json
- **CORS**: Konfigurierbar in Program.cs
- **Authentication**: Nicht implementiert (geplant)

## 📊 Performance

- **ONNX**: DirectML für GPU-Beschleunigung
- **Audio**: Optimierte FFT/MFCC in C#
- **Logging**: Asynchron via SignalR
- **Caching**: In-Memory für Model-Sessions

## 🚀 Deployment

### Entwicklung
- **Visual Studio**: Multi-Startup Projects
- **VS Code**: launch.json Konfiguration
- **Ports**: 8431/8432 (API/WebApp)

### Produktion
- **Reverse Proxy**: nginx oder IIS
- **HTTPS**: Zertifikate konfiguriert
- **Logging**: Zentrale Log-Aggregation

## 🔗 Verwandte Dokumentation

- [Development Setup](../Development/VISUAL_STUDIO_SETUP.md)
- [API Documentation](../API/README.md)
- [User Guides](../User-Guides/README.md)
- [Features](../Features/README.md)

---

**Letzte Aktualisierung:** 31. Dezember 2026