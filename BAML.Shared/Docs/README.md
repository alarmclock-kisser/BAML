# BAML Documentation

**Bio-Acoustics Machine Learning** - Audio Processing & ONNX Inference Platform

## 📚 Documentation Structure

```
BAML.Shared/Docs/
├── README.md                 # Diese Datei - Übersicht
├── Architecture/             # System-Architektur
├── Development/              # Entwickler-Dokumentation
├── Features/                 # Feature-Dokumentation
├── API/                      # API-Dokumentation
└── User-Guides/              # Benutzer-Anleitungen
```

## 🎯 Schnellzugriff

### Für Entwickler
- [Architecture Overview](Architecture/) - System-Design
- [Development Setup](Development/VISUAL_STUDIO_SETUP.md) - VS Code Setup
- [Implementation Details](Development/IMPLEMENTATION_SUMMARY.md) - Code-Struktur

### Für Benutzer
- [WebApp Guide](User-Guides/WebApp-README.md) - Blazor WebApp Anleitung
- [API Documentation](API/) - REST API Referenz

### Features
- [SignalR Logging](Features/SIGNALR_LOGGING.md) - Echtzeit-Logs

## 📖 Hauptdokumentation

### Architektur
- **System-Übersicht**: Gesamte BAML-Architektur
- **Projektkarten**: BAML.Api, BAML.WebApp, BAML.Client, etc.
- **Datenfluss**: Von Audio-Input zu ONNX-Inference

### Entwicklung
- **Setup-Anleitungen**: Visual Studio, VS Code
- **Coding-Standards**: Konventionen und Patterns
- **Build-Prozesse**: Kompilierung und Deployment

### API
- **REST Endpoints**: Media, OnnxModel, AudioInference
- **SignalR Hubs**: LogHub für Echtzeit-Logging
- **OpenAPI/Scalar**: Automatische API-Dokumentation

### Features
- **SignalR Logging**: Echtzeit-Log-Streaming
- **MudBlazor UI**: Modernes Web-Frontend
- **ONNX Integration**: Model-Loading und Inference

## 🔗 Verweise

### Projektdateien
- [Solution](../../BAML.slnx) - Haupt-Solution
- [BAML.Api](../../BAML.Api/) - REST API Projekt
- [BAML.WebApp](../../BAML.WebApp/) - Blazor WebApp
- [BAML.Client](../../BAML.Client/) - API Client Library
- [BAML.Runtime](../../BAML.Runtime/) - Core Runtime
- [BAML.Shared](../../BAML.Shared/) - Shared DTOs & Hubs

### Externe Ressourcen
- [ONNX Runtime](https://onnxruntime.ai/)
- [MudBlazor](https://mudblazor.com/)
- [SignalR](https://docs.microsoft.com/aspnet/core/signalr/)
- [Scalar API Reference](https://scalar.com/)

## 📝 Konventionen

### Dateibenennung
- **Kurzbeschreibung**: `FEATURE_NAME.md`
- **Mehrwort-Beschreibungen**: `FEATURE-NAME-SUBTOPIC.md`
- **Übersichten**: `README.md` in jedem Verzeichnis

### Struktur
1. **Überschrift**: `# Titel`
2. **Übersicht**: Kurze Beschreibung
3. **Hauptteile**: Mit `##` Überschriften
4. **Code-Beispiele**: Mit Syntax-Highlighting
5. **Links**: Zu verwandten Dokumenten

## 🔄 Wartung

### Neue Dokumente hinzufügen
1. Wähle appropriate Verzeichnis
2. Folge Namenskonvention
3. Füge Link in dieser README hinzu
4. Committe changes

### Updates
- **Regelmäßig prüfen**: veraltete Infos aktualisieren
- **Build-Status**: Muss aktuell bleiben
- **Code-Beispiele**: Müssen funktionieren

## 📄 Lizenz

Teil des BAML (Bio-Acoustics Machine Learning) Projekts.

---

**Letzte Aktualisierung:** 31. Dezember 2026