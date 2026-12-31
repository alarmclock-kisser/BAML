# Visual Studio Setup - Multiple Startup Projects

## 🚀 Multi-Startup Configuration

Um API und WebApp gleichzeitig in Visual Studio zu starten:

### Methode 1: Über die Solution Properties (Empfohlen)

1. **Rechtsklick auf die Solution** in Solution Explorer
2. Wähle **"BAML WebApp Properties"** (oder "Properties" falls nur eine Startup-Projekt-Konfiguration verfügbar ist)
3. Gehe zu **"Multiple startup projects"**
4. Wähle:
   - `BAML.Api` → Action: **Start**
   - `BAML.WebApp` → Action: **Start**
5. Klicke **OK**

### Methode 2: Über den Start-Button

1. Klicke auf den **Start-Button** (grüner Pfeil)
2. Wähle **"BAML WebApp Properties..."**
3. Aktiviere **"Allow multiple startup projects"**
4. Setze:
   - `BAML.Api` → **Start**
   - `BAML.WebApp` → **Start**
5. Klicke **OK**

### Methode 3: Über launchSettings.json (Bereits konfiguriert)

Beide Projekte haben bereits `Properties/launchSettings.json`:

**BAML.Api:**
- HTTP: `http://localhost:8431`
- HTTPS: `https://localhost:18431`

**BAML.WebApp:**
- HTTP: `http://localhost:8432`
- HTTPS: `https://localhost:18432`

---

## 🎯 Empfohlene Konfiguration

### Option A: Nur HTTP (einfacher)

**BAML.Api - launchSettings.json:**
```json
{
  "profiles": {
    "http": {
      "commandName": "Project",
      "applicationUrl": "http://localhost:8431",
      "launchBrowser": false
    }
  }
}
```

**BAML.WebApp - launchSettings.json:**
```json
{
  "profiles": {
    "http": {
      "commandName": "Project",
      "applicationUrl": "http://localhost:8432",
      "launchBrowser": true
    }
  }
}
```

### Option B: HTTP + HTTPS (für Production-ähnliche Umgebung)

**BAML.Api:**
- HTTP: `http://localhost:8431`
- HTTPS: `https://localhost:18431` (mit Scalar API Documentation)

**BAML.WebApp:**
- HTTP: `http://localhost:8432`
- HTTPS: `https://localhost:18432`

---

## 🔧 Debug-Konfiguration

### Breakpoints setzen

1. Öffne `BAML.Api/Controllers/MediaController.cs`
2. Setze Breakpoint in einer Methode (z.B. `Upload`)
3. Starte mit Multi-Startup
4. WebApp aufrufen → Breakpoint wird getroffen

### Logging ansehen

**API Logs:**
- Output Window → "Debug"
- Oder: `BAML.Shared/Logs/` (RoFMLogger)

**WebApp Logs:**
- Output Window → "Debug"
- Browser Console (F12)

---

## 🐛 Troubleshooting

### Problem: "Multiple startup projects" ist nicht verfügbar

**Lösung:**
- Stelle sicher, dass beide Projekte in der Solution sind
- Rechtsklick auf Solution → "Add" → "Existing Project"
- Füge beide `.csproj` Dateien hinzu

### Problem: Ports sind bereits belegt

**Lösung:**
```bash
# Finde Prozess auf Port 8431
netstat -ano | findstr :8431

# Kill Prozess ( ersetze <PID> durch die Prozess-ID)
taskkill /PID <PID> /F
```

### Problem: WebApp kann API nicht erreichen

**Prüfe:**
1. API läuft auf `http://localhost:8431`?
2. `appsettings.json` in WebApp hat korrekte URL?
3. Firewall blockiert nicht?

---

## 📝 Schnellstart-Befehle

### Nur API starten
```bash
dotnet run --project BAML.Api/BAML.Api.csproj
```

### Nur WebApp starten
```bash
dotnet run --project BAML.WebApp/BAML.WebApp.csproj
```

### Beide starten (in 2 Terminals)
```bash
# Terminal 1
cd BAML.Api
dotnet run

# Terminal 2
cd BAML.WebApp
dotnet run
```

---

## ✅ Checkliste

- [ ] Solution打开 in Visual Studio
- [ ] "Multiple startup projects" aktiviert
- [ ] BAML.Api → Start
- [ ] BAML.WebApp → Start
- [ ] F5 gedrückt
- [ ] Browser öffnet sich automatisch mit WebApp
- [ ] API ist erreichbar unter http://localhost:8431
- [ ] WebApp ist erreichbar unter http://localhost:8432
- [ ] WebApp kann mit API kommunizieren

---

## 🎨 Screenshots

### Visual Studio Solution Properties

```
Solution 'BAML' (2 projects)
├── BAML.Api
│   └── Action: Start
├── BAML.WebApp
│   └── Action: Start
└── Other Projects
    └── Action: None
```

### Debug Output

```
'launchSettings.json' file uses anonymous objects schema.
Now using 'http' profile of BAML.Api.
Listening on http://localhost:8431

Now using 'http' profile of BAML.WebApp.
Listening on http://localhost:8432
```

---

## 🚀 Production Deployment

Für Production:
1. Konfiguriere echte Hostnames und Ports
2. Setze `ASPNETCORE_ENVIRONMENT=Production`
3. Konfiguriere HTTPS-Zertifikate
4. Setze CORS-Policies in API
5. Konfiguriere Reverse Proxy (nginx, IIS)

---

**Fertig!** Jetzt kannst du beide Projekte gleichzeitig starten und developen. 🎉
