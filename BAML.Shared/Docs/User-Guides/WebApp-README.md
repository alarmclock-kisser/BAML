# BAML WebApp

Blazor WebAssembly Application für die BAML (Bio-Acoustics Machine Learning) Platform mit MudBlazor UI.

## 🏗️ Architektur

```
BAML.WebApp/
├── Components/
│   ├── Pages/           # Razor Pages (Home, Media, Models, Inference, Devices)
│   └── Layout/          # MainLayout, NavMenu
├── Services/            # Business Logic & API Integration
│   ├── IApiClientService.cs
│   ├── ApiClientService.cs
│   ├── INotificationService.cs
│   ├── NotificationService.cs
│   ├── IFileUploadService.cs
│   └── FileUploadService.cs
├── ViewModels/          # MVVM Pattern
│   ├── Base/
│   │   └── PageModelBase.cs
│   ├── MediaLibraryViewModel.cs
│   ├── ModelRepositoriesViewModel.cs
│   ├── InferenceViewModel.cs
│   └── DevicesViewModel.cs
└── Program.cs           # DI Configuration
```

## 🎨 Features

### MudBlazor UI
- Modernes Material Design
- Responsive Layout
- Dark/Light Theme Support
- Snackbar Notifications (TODO: Implement with MudBlazor 8.x)

### Pages
- **Home**: Dashboard mit Schnellzugriff
- **Media Library**: Audio/Image Upload & Verwaltung
- **ONNX Models**: Model Repository Management
- **Inference**: Audio Feature Extraction & Model Inference
- **Devices**: ONNX Execution Device Overview

### Services
- `IApiClientService`: Wrapper um BAML.Client ApiClient
- `INotificationService`: User notifications (console-based for now)
- `IFileUploadService`: File upload management

### ViewModels
- MVVM Pattern mit `PageModelBase`
- Async/Await mit Error Handling
- Loading States & Error Messages
- Dependency Injection-ready

## 🔧 Konfiguration

### appsettings.json
```json
{
  "BamlApi": {
    "BaseUrl": "http://localhost:8431",
    "LogLevel": 5
  }
}
```

### Ports
- **API**: http://localhost:8431 (HTTP), https://localhost:18431 (HTTPS)
- **WebApp**: http://localhost:8432 (HTTP), https://localhost:18432 (HTTPS)

## 🚀 Start

```bash
# API starten
dotnet run --project ../BAML.Api/BAML.Api.csproj

# WebApp starten
dotnet run --project BAML.WebApp.csproj
```

Dann öffnen: http://localhost:8432

## 📦 Dependencies

- **MudBlazor** 8.4.0 - Material Design UI Components
- **BAML.Client** - API Client Library
- **BAML.Runtime** - Shared DTOs & Models
- **alarmclock-kisser.MediaHandling** - Media types (IMediaInfo, IMediaData)
- **RoFMLogger** - Rolling file logging

## 🎯 Usage

### Upload Audio
1. Gehe zu "Media Library"
2. Klicke "Datei hochladen"
3. Wähle eine .wav/.mp3/.flac Datei
4. Datei wird automatisch zur Mediathek hinzugefügt

### Load Model
1. Gehe zu "ONNX Models"
2. Klicke "Laden" neben einem Model Repository
3. Model wird mit DirectML geladen

### Run Inference
1. Gehe zu "Inference"
2. Wähle Audio-Datei und Session
3. Konfiguriere Parameter (Sample Rate, Mel Bands, etc.)
4. Klicke "Inferenz starten"
5. Ergebnisse werden angezeigt

## 🐛 Known Issues

- File Upload Service benötigt JS Interop für "Trigger File Input"
- Notifications sind nur console-based (MudBlazor 8.x breaking changes)
- AMD64/MSIL Warning ist bekannt und harmlos

## 📝 TODO

- [ ] Implement proper MudBlazor 8.x notifications
- [ ] Add JS Interop for file upload trigger
- [ ] Add Settings page with API configuration
- [ ] Add real-time inference progress
- [ ] Add model details view
- [ ] Add audio waveform visualization

## 📄 License

Part of the BAML project.