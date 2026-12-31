# BAML Troubleshooting

**Bio-Acoustics Machine Learning** - Häufige Probleme und Lösungen

## 🐛 DI (Dependency Injection) Probleme

### Problem: "Unable to resolve service for type 'IRollingFileMemoryLogger'"

**Fehlermeldung:**
```
System.AggregateException: Some services are not able to be constructed 
(Error while validating the service descriptor 'ServiceType: BAML.Shared.Hubs.LogBroadcaster 
Lifetime: Singleton ImplementationType: BAML.Shared.Hubs.LogBroadcaster': 
Unable to resolve service for type 'RoFMLogger.IRollingFileMemoryLogger' 
while attempting to activate 'BAML.Shared.Hubs.LogBroadcaster'.)
```

**Ursache:**
`LogBroadcaster` benötigt `IRollingFileMemoryLogger`, aber nur `RollingFileMemoryLogger` ist registriert.

**Lösung:**
In `Program.cs` beide Interfaces registrieren:

```csharp
var rofmLogger = new RoFMLogger.RollingFileMemoryLogger(rofmlOptions);
rofmlLogger.ConfigureSaveToRepository(true, repoLogsDir, rofmlOptions.MaxRepositoryLogFiles);

// ✅ BEIDE registrieren
builder.Services.AddSingleton<RoFMLogger.RollingFileMemoryLogger>(rofmLogger);
builder.Services.AddSingleton<RoFMLogger.IRollingFileMemoryLogger>(rofmLogger);
builder.Services.AddSingleton<ILogger>(rofmLogger);
```

**Betroffene Projekte:**
- `BAML.Api/Program.cs`
- `BAML.WebApp/Program.cs`

---

## 🔧 Build-Probleme

### Problem: "The type or namespace name 'Hub' could not be found"

**Ursache:**
SignalR-Package fehlt oder falsche Version.

**Lösung:**
```bash
# Für .NET 10 die richtige Version verwenden
dotnet add package Microsoft.AspNetCore.SignalR --version 1.2.15
dotnet add package Microsoft.AspNetCore.SignalR.Client --version 10.0.16
```

---

### Problem: "The type or namespace name 'HubConnection' could not be found"

**Ursache:**
SignalR Client Package fehlt.

**Lösung:**
```csharp
using Microsoft.AspNetCore.SignalR.Client;
```

Und Package hinzufügen:
```bash
dotnet add package Microsoft.AspNetCore.SignalR.Client --version 10.0.16
```

---

## 🌐 Runtime-Probleme

### Problem: "Disconnected" in Log-Sidebar

**Ursache:**
API läuft nicht oder SignalR Hub ist nicht gemappt.

**Lösung:**
1. Prüfe, ob API läuft: http://localhost:8431
2. Prüfe, ob Hub gemappt ist in `Program.cs`:
```csharp
app.MapHub<BAML.Shared.Hubs.LogHub>("/hubs/log");
```
3. Prüfe Browser-Konsole auf Fehler

---

### Problem: "Keine Logs in Sidebar"

**Ursache:**
Logger wird nicht初始iert oder Log-Verzeichnis existiert nicht.

**Lösung:**
1. Prüfe, ob Log-Verzeichnisse existieren:
   - `BAML.Shared/Logs/Server/`
   - `BAML.Shared/Logs/Client/`
2. Teste mit `LogInfo("Test")` in API
3. Prüfe, ob `LogBroadcaster` registriert ist

---

### Problem: "Port already in use"

**Fehlermeldung:**
```
Address already in use
```

**Ursache:**
Ein anderer Prozess nutzt den Port.

**Lösung:**
```powershell
# Finde Prozess auf Port 8431
Get-Process -Id (Get-NetTCPConnection -LocalPort 8431).OwningProcess

# Kill Prozess
Stop-Process -Id <PID> -Force

# Oder alle dotnet-Prozesse killen
taskkill /F /IM dotnet.exe
```

---

## 📦 Package-Probleme

### Problem: "NU1102: Version found in LocalNuStore"

**Ursache:**
Falsche Package-Version für .NET 10.

**Lösung:**
Verwende die neuesten stabilen Versionen:
```xml
<PackageReference Include="Microsoft.AspNetCore.SignalR" Version="1.2.15" />
<PackageReference Include="Microsoft.AspNetCore.SignalR.Client" Version="10.0.16" />
<PackageReference Include="MudBlazor" Version="9.17.0" />
```

---

### Problem: "NU1902: Security vulnerability"

**Ursache:**
Verwendete Package-Version hat bekannte Sicherheitslücken.

**Lösung:**
```bash
# Finde outdated Packages
dotnet list package --outdated

# Aktualisiere Package
dotnet add package PackageName --version X.Y.Z
```

---

## 🔄 SignalR-Probleme

### Problem: "SignalR connection failed"

**Ursache:**
CORS-Konfiguration oder falsche URL.

**Lösung:**
In `Program.cs` der API:
```csharp
builder.Services.AddSignalR();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://localhost:8432")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});
```

---

### Problem: "Logs werden nicht empfangen"

**Ursache:**
Event-Handler wurde nicht registriert.

**Lösung:**
In `LogStreamService.cs`:
```csharp
_hubConnection.On<DateTime, string>("LogWritten", (timestamp, line) =>
{
    // Log verarbeiten
});
```

---

## 🎨 UI-Probleme

### Problem: "Log-Sidebar wird nicht angezeigt"

**Ursache:**
Component wurde nicht in Layout eingefügt.

**Lösung:**
In `MainLayout.razor`:
```razor
<MudMainContent>
    <!-- Content -->
</MudMainContent>

<LogSidebar />  <!-- HIER EINFÜGEN -->
```

---

### Problem: "CSS/JS wird nicht geladen"

**Ursache:**
Dateien fehlen oder Pfade sind falsch.

**Lösung:**
Prüfe in `App.razor`:
```html
<link rel="stylesheet" href="log-sidebar.css" />
<script src="log-sidebar.js"></script>
```

Und dass Dateien in `wwwroot/` existieren.

---

## 📝 Logging-Probleme

### Problem: "Logs werden nicht geschrieben"

**Ursache:**
RoFMLogger ist nicht konfiguriert.

**Lösung:**
In `Program.cs`:
```csharp
var rofmlOptions = new RollingFileMemoryLoggerOptions
{
    LogDirectory = repoLogsDir,
    SaveToRepository = true,
    SaveToRepositoryCustomFilePath = repoLogsDir
};

var rofmLogger = new RollingFileMemoryLogger(rofmlOptions);
rofmlLogger.ConfigureSaveToRepository(true, repoLogsDir, rofmlOptions.MaxRepositoryLogFiles);
```

---

### Problem: "Falsche Log-Verzeichnisse"

**Ursache:**
`FindRepositoryRoot` funktioniert nicht.

**Lösung:**
Prüfe, ob `.slnx` oder `.sln` Datei im Verzeichnis existiert:
```csharp
private static string FindRepositoryRoot(string startDirectory)
{
    var dir = new DirectoryInfo(startDirectory);
    while (dir != null &&
           !dir.EnumerateFiles("*.slnx").Any() &&
           !dir.EnumerateFiles("*.sln").Any())
    {
        dir = dir.Parent;
    }

    return dir?.FullName ?? startDirectory;
}
```

---

## 🚀 Performance-Probleme

### Problem: "Langsame Inferenz"

**Ursache:**
CPU statt GPU wird verwendet.

**Lösung:**
1. Prüfe, ob DirectML verfügbar ist
2. Prüfe devices Endpoint: http://localhost:8431/api/DirectMl/devices
3. Initialisiere DirectML über API

---

### Problem: "Hohe Speichernutzung"

**Ursache:**
Zu viele Model-Sessions oder Audio-Dateien im Speicher.

**Lösung:**
1. Unload nicht benötigte Models
2. Lösche alte Sessions
3. Restart API

---

## 🔍 Debugging-Tipps

### Logs ansehen

**API:**
- Output Window in Visual Studio
- `BAML.Shared/Logs/Server/`
- Browser-Konsole (F12)

**WebApp:**
- Output Window in Visual Studio
- `BAML.Shared/Logs/Client/`
- Browser-Konsole (F12)

---

### SignalR Debugging

```javascript
// Browser Console
const connection = new signalR.HubConnectionBuilder()
    .withUrl("http://localhost:8431/hubs/log")
    .build();

connection.on("LogWritten", (timestamp, line) => {
    console.log(timestamp, line);
});

connection.start().then(() => {
    console.log("Connected!");
}).catch((err) => {
    console.error(err);
});
```

---

### DI Debugging

```csharp
// In Program.cs nach builder.Build()
var scope = app.Services.CreateScope();
var logger = scope.ServiceProvider.GetRequiredService<IRollingFileMemoryLogger>();
logger.LogInfo("DI Test");
```

---

## 📞 Weitere Hilfe

### Dokumente
- [Architecture](../Architecture/README.md)
- [Development](../Development/README.md)
- [API](../API/README.md)
- [Features](../Features/README.md)

### Externe Ressourcen
- [ONNX Runtime Issues](https://github.com/microsoft/onnxruntime/issues)
- [MudBlazor Documentation](https://mudblazor.com/)
- [SignalR Documentation](https://docs.microsoft.com/aspnet/core/signalr/)

---

**Letzte Aktualisierung:** 31. Dezember 2026