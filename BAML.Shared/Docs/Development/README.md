# BAML Development

**Bio-Acoustics Machine Learning** - Entwickler-Dokumentation

## 🚀 Quick Start

### Voraussetzungen
- .NET 10 SDK
- Visual Studio 2022 oder VS Code
- Git

### Setup

1. **Repository klonen:**
```bash
git clone <repo-url>
cd BAML
```

2. **Dependencies restoren:**
```bash
dotnet restore BAML.slnx
```

3. **Bauen:**
```bash
dotnet build BAML.slnx
```

4. **Starten:**
```bash
# API
dotnet run --project BAML.Api/BAML.Api.csproj

# WebApp
dotnet run --project BAML.WebApp/BAML.WebApp.csproj
```

---

## 📋 Entwicklungsumgebung

### Visual Studio

**Multi-Startup konfigurieren:**
1. Rechtsklick auf Solution → Properties
2. "Multiple startup projects" aktivieren
3. Setze:
   - `BAML.Api` → Start
   - `BAML.WebApp` → Start
4. F5 drücken

**Dokumentation:** [VISUAL_STUDIO_SETUP.md](VISUAL_STUDIO_SETUP.md)

### VS Code

**launch.json verwenden:**
1. F5 drücken
2. Wähle "Launch API + WebApp"
3. Beide Projekte starten automatisch

**Konfiguration:** `.vscode/launch.json`

---

## 🏗️ Projektstruktur

```
BAML/
├── BAML.Api/              # REST API
│   ├── Controllers/       # API Endpoints
│   ├── Program.cs         # Startup
│   └── appsettings.json   # Konfiguration
├── BAML.WebApp/           # Blazor Frontend
│   ├── Components/        # Razor Components
│   ├── Services/          # Business Logic
│   ├── ViewModels/        # MVVM ViewModels
│   └── wwwroot/           # Static Assets
├── BAML.Client/           # API Client
│   └── ApiClient.cs       # Client Implementation
├── BAML.Runtime/          # Core Runtime
│   ├── OnnxModelStore.cs  # Model Management
│   └── DirectMlService.cs # GPU Services
├── BAML.Core/             # Audio Processing
│   └── AudioProcessor.cs  # Feature Extraction
└── BAML.Shared/           # Shared Code
    ├── Dtos/              # Data Transfer Objects
    ├── Hubs/              # SignalR Hubs
    └── Docs/              # Documentation
```

---

## 🔧 Coding-Standards

### Naming Conventions
- **Classes**: `PascalCase`
- **Interfaces**: `I` + `PascalCase`
- **Methods**: `PascalCase`
- **Private Fields**: `_camelCase`
- **Parameters**: `camelCase`

### Code-Stil
```csharp
// ✅ Gut
public class AudioProcessor
{
    private readonly ILogger _logger;
    
    public AudioProcessor(ILogger logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }
    
    public async Task<float[]> ExtractFeaturesAsync(float[] samples)
    {
        // Implementation
    }
}

// ❌ Schlecht
public class audioprocessor
{
    private ILogger logger;
    
    public audioprocessor(ILogger logger)
    {
        this.logger = logger;
    }
    
    public Task<float[]> extractfeatures(float[] samples)
    {
        // Implementation
    }
}
```

### Error Handling
```csharp
public async Task<ResultType?> DoSomethingAsync()
{
    try
    {
        // Operation
        return result;
    }
    catch (Exception ex)
    {
        await _logger.LogAsync(ex);
        return null;
    }
}
```

---

## 🧪 Testing

### Unit Tests
```bash
dotnet test BAML.Tests/BAML.Tests.csproj
```

### Integration Tests
```bash
# API starten
dotnet run --project BAML.Api/BAML.Api.csproj

# Tests ausführen
dotnet test --filter Category=Integration
```

---

## 📦 Dependencies

### Haupt-Packages
- **Microsoft.AspNetCore.OpenApi**: 10.0.16
- **Scalar.AspNetCore**: 3.6.0
- **MudBlazor**: 9.17.0
- **Microsoft.ML.OnnxRuntime.Gpu**: 1.32.0
- **Microsoft.ML.Tokenizers**: 3.0.0
- **RoFMLogger**: 1.1.5
- **alarmclock-kisser.MediaHandling**: 1.4.0

### Version Updates
```bash
# Alle Packages aktualisieren
dotnet list package --outdated

# Specific Package aktualisieren
dotnet add package PackageName --version X.Y.Z
```

---

## 🐛 Debugging

### Breakpoints setzen
1. Visual Studio oder VS Code öffnen
2. Klick in den Rand-Editor links
3. F5 drücken zum Starten

### Logging ansehen
- **Output Window**: "Debug" auswählen
- **Log-Dateien**: `BAML.Shared/Logs/`
- **Browser Console**: F12 für Frontend

### SignalR Debugging
```javascript
// Browser Console
const connection = new signalR.HubConnectionBuilder()
    .withUrl("http://localhost:8431/hubs/log")
    .build();
    
connection.on("LogWritten", (timestamp, line) => {
    console.log(timestamp, line);
});
    
connection.start();
```

---

## 🔄 Build & Deployment

### Debug Build
```bash
dotnet build --configuration Debug
```

### Release Build
```bash
dotnet build --configuration Release
```

### Publish
```bash
dotnet publish BAML.Api/BAML.Api.csproj --configuration Release
dotnet publish BAML.WebApp/BAML.WebApp.csproj --configuration Release
```

---

## 📝 Git Workflow

### Branches
- `main`: Production-Ready
- `develop`: Development
- `feature/*`: Neue Features
- `bugfix/*`: Bug Fixes

### Commits
```bash
git add .
git commit -m "feat: add new feature"
git push origin feature/new-feature
```

**Commit-Messages:**
- `feat:` Neue Feature
- `fix:` Bug Fix
- `docs:` Dokumentation
- `style:` Code-Stil
- `refactor:` Refactoring
- `test:` Tests
- `chore:` Maintenance

---

## 🔗 Verwandte Dokumentation

- [Architecture](../Architecture/README.md)
- [API Documentation](../API/README.md)
- [Features](../Features/README.md)
- [User Guides](../User-Guides/README.md)

---

**Letzte Aktualisierung:** 31. Dezember 2026