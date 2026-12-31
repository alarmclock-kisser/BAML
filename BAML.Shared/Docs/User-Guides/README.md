# BAML User Guides

**Bio-Acoustics Machine Learning** - Benutzer-Anleitungen

## 📚 Verfügbare Guides

### WebApp
- [WebApp README](WebApp-README.md) - Blazor WebApp Anleitung

---

## 🚀 Schnellstart

### 1. Anwendung starten

**Visual Studio:**
1. Solution öffnen
2. Multiple Startup Projects konfigurieren
3. F5 drücken

**VS Code:**
1. F5 drücken
2. "Launch API + WebApp" wählen

**Manuell:**
```bash
# Terminal 1 - API
dotnet run --project BAML.Api/BAML.Api.csproj

# Terminal 2 - WebApp
dotnet run --project BAML.WebApp/BAML.WebApp.csproj
```

### 2. WebApp öffnen

Browser öffnen: **http://localhost:8432**

### 3. Audio hochladen

1. Gehe zu "Media Library"
2. Klicke "Datei hochladen"
3. Wähle eine .wav, .mp3 oder .flac Datei
4. Datei wird zur Mediathek hinzugefügt

### 4. Model laden

1. Gehe zu "ONNX Models"
2. Klicke "Laden" neben einem Model Repository
3. Model wird mit DirectML geladen

### 5. Inferenz ausführen

1. Gehe zu "Inference"
2. Wähle Audio-Datei
3. Wähle Session (optional)
4. Konfiguriere Parameter
5. Klicke "Inferenz starten"
6. Ergebnisse werden angezeigt

---

## 🎯 Hauptfunktionen

### Media Library
- **Upload**: Audio und Bild-Dateien hochladen
- **Browse**: Alle Medien durchsuchen
- **Filter**: Nach Typ filtern (Audio/Bilder)
- **Delete**: Medien löschen

### ONNX Models
- **List**: Verfügbare Model Repositories
- **Load**: Model mit DirectML laden
- **Unload**: Model entladen
- **Status**: Geladene Sessions anzeigen

### Inference
- **Audio Selection**: Audio-Datei auswählen
- **Session Selection**: Model-Session wählen
- **Parameter**: Feature-Extraktion konfigurieren
- **Run**: Inferenz ausführen
- **Results**: Tensor-Outputs anzeigen

### Devices
- **List**: ONNX Execution Devices anzeigen
- **Status**: Initialisierungs-Status
- **Memory**: VRAM-Verfügbarkeit

---

## 🔧 Konfiguration

### API Base URL

In `appsettings.json`:
```json
{
  "BamlApi": {
    "BaseUrl": "http://localhost:8431"
  }
}
```

### Logging Level

In `appsettings.json`:
```json
{
  "BamlApi": {
    "LogLevel": 5
  }
}
```

**Level:**
- 0: None
- 1: Critical
- 2: Error
- 3: Warning
- 4: Information
- 5: Debug (alle Logs)

---

## 📊 Feature-Parameter

### Log-Mel
- **Num Mel Bands**: 80-256 (Standard: 128)
- **FFT Size**: 1024-4096 (Standard: 2048)
- **Hop Length**: 256-1024 (Standard: 512)
- **Sample Rate**: 16000-48000 (Standard: 32000)

### MFCC
- **Num Coefficients**: 13-40 (Standard: 13)
- **FFT Size**: 1024-4096 (Standard: 2048)
- **Hop Length**: 256-1024 (Standard: 512)

---

## 🐛 Troubleshooting

### Problem: "Keine Medien gefunden"

**Lösung:**
1. Prüfe, ob API läuft
2. Lade eine Datei hoch
3. Aktualisiere die Seite

### Problem: "Model laden fehlgeschlagen"

**Lösung:**
1. Prüfe, ob .onnx Datei im Model-Verzeichnis ist
2. Prüfe, ob genug VRAM verfügbar ist
3. Siehe Logs in der Sidebar

### Problem: "Inferenz fehlgeschlagen"

**Lösung:**
1. Prüfe, ob Model geladen ist
2. Prüfe, ob Audio-Datei ausgewählt ist
3. Prüfe Parameter (Sample Rate, etc.)

### Problem: "Keine Geräte gefunden"

**Lösung:**
1. Prüfe, ob GPU verfügbar ist
2. Prüfe, ob DirectML installiert ist
3. Initialisiere DirectML über API

---

## 📱 Browser-Kompatibilität

### Unterstützt
- ✅ Chrome/Edge (Chromium)
- ✅ Firefox
- ✅ Safari

### Nicht unterstützt
- ❌ Internet Explorer
- ❌ Alte Browser-Versionen

---

## 🔗 Verwandte Dokumentation

- [WebApp README](WebApp-README.md)
- [API Documentation](../API/README.md)
- [Features](../Features/README.md)

---

**Letzte Aktualisierung:** 31. Dezember 2026