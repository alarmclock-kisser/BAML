# SignalR Logging System

## 🎯 Übersicht

Echtzeit-Logging-System mit SignalR für BAML (Bio-Acoustics Machine Learning):
- **API Logs**: Server-seitige Logs von der BAML.Api
- **Frontend Logs**: Client-seitige Logs von der BAML.WebApp
- **Log Sidebar**: Resizable Sidebar mit Auto-Scroll, Copy, Clear, Word-Wrap

## 📁 Struktur

```
BAML.Shared/
├── Hubs/
│   └── LogHub.cs              # SignalR Hub + Broadcaster
└── Logs/
    ├── Server/                # API Logs (RoFMLogger)
    └── Client/                # WebApp Logs (RoFMLogger)

BAML.WebApp/
├── Services/
│   ├── ILogStreamService.cs   # Interface
│   └── LogStreamService.cs    # SignalR Client + Log Management
├── Components/
│   └── Shared/
│       └── LogSidebar.razor   # UI Component
└── wwwroot/
    ├── log-sidebar.css        # Styling
    └── log-sidebar.js         # JS Interop (Scroll)
```

## 🔧 Konfiguration

### API (BAML.Api/Program.cs)

```csharp
// SignalR für Log-Streaming
builder.Services.AddSignalR();
builder.Services.AddSingleton<BAML.Shared.Hubs.LogBroadcaster>();

// Hub mappen
app.MapHub<BAML.Shared.Hubs.LogHub>("/hubs/log");

// Logger in BAML.Shared\Logs\Server
var repoLogsDir = Path.Combine(FindRepositoryRoot(AppContext.BaseDirectory), 
                                "BAML.Shared", "Logs", "Server");
```

### WebApp (BAML.WebApp/Program.cs)

```csharp
// Logger in BAML.Shared\Logs\Client
var repoLogsDir = Path.Combine(FindRepositoryRoot(AppContext.BaseDirectory), 
                                "BAML.Shared", "Logs", "Client");

// LogStreamService registrieren
builder.Services.AddSingleton<ILogStreamService, LogStreamService>();
```

## 🚀 Verwendung

### API Logs sehen

1. Starte beide Projekte (API + WebApp)
2. Klicke auf das Bug-Icon unten rechts
3. Sidebar öffnet sich
4. Wähle "API Logs" Tab
5. Logs erscheinen in Echtzeit

### Frontend Logs sehen

1. Klicke auf "Frontend Logs" Tab
2. Sieh alle Client-seitigen Logs

### Features

| Button | Funktion |
|--------|----------|
| **API Logs** | Wechsel zu Server-Logs |
| **Frontend Logs** | Wechsel zu Client-Logs |
| **Copy** | Alle Logs in Zwischenablage kopieren |
| **Clear** | Log-Ansicht leeren |
| **Word Wrap** | Zeilenumbruch ein/aus |
| **Arrow Down** | Zum Ende scrollen |
| **Auto-Scroll** | Automatisch nach unten scrollen |

## 📝 Log-Dateien

### Server (API)
```
BAML.Shared/Logs/Server/
├── baml-api-20261231.log
├── baml-api-20261230.log
└── ...
```

### Client (WebApp)
```
BAML.Shared/Logs/Client/
├── baml-webapp-20261231.log
├── baml-webapp-20261230.log
└── ...
```

## 🔄 SignalR Events

### Hub Method: `LogWritten`

**Sender:** API (LogBroadcaster)  
**Empfänger:** WebApp (LogStreamService)

```csharp
// API sendet
_hubContext.Clients.All.SendAsync("LogWritten", timestamp, line);

// WebApp empfängt
_hubConnection.On<DateTime, string>("LogWritten", (timestamp, line) => {
    // Log verarbeiten
});
```

## 🎨 Styling

Die Sidebar ist am unteren Bildschirmrand positioniert:
- **Höhe:** 300px (erweiterbar)
- **Breite:** Max 600px
- **Theme:** Dunkles Schema (wie VS Code)
- **Font:** Consolas/Courier (Monospace)

## 🐛 Troubleshooting

### Problem: "Disconnected" Chip

**Lösung:**
1. Prüfe, ob API läuft (http://localhost:8431)
2. Prüfe, ob SignalR Hub gemappt ist
3. Siehe Browser-Konsole auf Fehler

### Problem: Keine Logs

**Lösung:**
1. Prüfe, ob RoFMLogger konfiguriert ist
2. Prüfe Log-Verzeichnisse
3. Teste mit `LogInfo("Test")` in API

### Problem: Auto-Scroll funktioniert nicht

**Lösung:**
1. Prüfe, ob JS-Datei geladen wird
2. Siehe Browser-Konsole auf JS-Fehler
3. Manuell auf Arrow-Down-Button klicken

## 📦 Packages

- **Microsoft.AspNetCore.SignalR** 1.2.15 (API)
- **Microsoft.AspNetCore.SignalR.Client** 10.0.16 (WebApp)
- **MudBlazor** 9.17.0 (UI Components)
- **RoFMLogger** 1.1.5 (File Logging)

## 🔗 Related Files

- `BAML.Shared/Hubs/LogHub.cs` - SignalR Hub
- `BAML.WebApp/Services/LogStreamService.cs` - Client Service
- `BAML.WebApp/Components/Shared/LogSidebar.razor` - UI
- `BAML.WebApp/wwwroot/log-sidebar.css` - Styles
- `BAML.WebApp/wwwroot/log-sidebar.js` - JS Interop

---

**Fertig!** Die Log-Sidebar ist jetzt in der WebApp integriert und zeigt Echtzeit-Logs von API und Frontend. 🎉
