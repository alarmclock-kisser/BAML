# Visual Studio - Multi-Startup konfigurieren

## 🚀 API + WebApp gleichzeitig starten

### Schritt-für-Schritt Anleitung:

#### 1. Solution Properties öffnen

**Methode A:** Rechtsklick auf Solution → "BAML WebApp Properties"  
**Methode B:** Menü "View" → "Solution Explorer" → Rechtsklick auf Solution

#### 2. Multiple Startup Projects aktivieren

1. Im Properties-Fenster: **"Multiple startup projects"** auswählen
2. Radio-Button **"Allow multiple startup projects"** aktivieren

#### 3. Startup-Aktionen festlegen

```
Startup project    Action
─────────────────────────────────
BAML.Api           Start
BAML.WebApp        Start
```

**Achtung:** Nur "Start" und "None" sind verfügbar (nicht "Debug")

#### 4. Speichern & Starten

1. Klicke **"OK"**
2. Drücke **F5** oder klicke auf den grünen Start-Button

---

## 📋 Was passiert dann?

Visual Studio startet beide Projekte in separaten Debug-Prozessen:

```
Debug Output:
─────────────────────────────────────────────────────
'BAML.Api' (process 12345):
  Now listening on: http://localhost:8431
  Application started. Press Ctrl+C to shut down.

'BAML.WebApp' (process 12346):
  Now listening on: http://localhost:8432
  Application started. Press Ctrl+C to shut down.
─────────────────────────────────────────────────────
```

---

## 🌐 Browser-Aufruf

- **WebApp:** http://localhost:8432 (oder https://localhost:18432)
- **API Docs:** http://localhost:8431/scalar (nur mit HTTPS-Profil)

---

## 🔧 Alternative: Nur ein Projekt starten

Wenn du nur eines starten willst:

1. Solution Properties → "Single startup project"
2. Wähle aus dropdown:
   - `BAML.Api`
   - `BAML.WebApp`

---

## 🐛 Troubleshooting

### Problem: "Multiple startup projects" ist ausgegraut

**Lösung:**
- Stelle sicher, dass die Solution geladen ist
- Rechtsklick auf Solution → "Reload Project"
- VS neu starten

### Problem: Ports sind belegt

**Lösung:**
```powershell
# Finde und kill Prozess auf Port 8431
Get-Process -Id (Get-NetTCPConnection -LocalPort 8431).OwningProcess | Stop-Process -Force

# Oder taskkill
taskkill /F /IM dotnet.exe
```

### Problem: WebApp findet API nicht

**Prüfe:**
1. API läuft? (http://localhost:8431 erreichbar?)
2. `appsettings.json` korrekt?
   ```json
   {
     "BamlApi": {
       "BaseUrl": "http://localhost:8431"
     }
   }
   ```

---

## 💡 Tipps

### Breakpoints in beiden Projekte

1. Setze Breakpoints in `BAML.Api/Controllers/*.cs`
2. Setze Breakpoints in `BAML.WebApp/Services/*.cs`
3. Starte mit Multi-Startup
4. Beide Debug-Sessions laufen parallel

### Output Window filtern

```
Output Window → "Show output from:" → 
  - "Debug" (beide Prozesse)
  -oder einzeln filtern über Dropdown
```

### schnell stoppen

- **F5** → Stop Debugging (beide Prozesse)
- **Shift+F5** → Stop Debugging (nur aktives Fenster)

---

## 📸 Screenshot-Anleitung

### Solution Properties Dialog:

```
┌─────────────────────────────────────────┐
│ BAML WebApp Properties                  │
├─────────────────────────────────────────┤
│ ● Single startup project                │
│ ○ Multiple startup projects             │ ← WÄHLE DIESES
├─────────────────────────────────────────┤
│ [OK] [Cancel] [Apply]                   │
└─────────────────────────────────────────┘
```

### Multiple Startup Projects:

```
┌─────────────────────────────────────────┐
│ Multiple startup projects               │
├─────────────────────────────────────────┤
│ ☑ Allow multiple startup projects       │ ← AKTIVIEREN
├─────────────────────────────────────────┤
│ Startup project      Action             │
│ ─────────────────────────────────────── │
│ BAML.Api             [Start    ▼]       │ ← START
│ BAML.WebApp          [Start    ▼]       │ ← START
│ BAML.Client          [None     ▼]       │
│ BAML.Core            [None     ▼]       │
│ BAML.Runtime         [None     ▼]       │
│ BAML.Shared          [None     ▼]       │
├─────────────────────────────────────────┤
│ [OK] [Cancel]                           │
└─────────────────────────────────────────┘
```

---

## ✅ Checkliste

- [ ] Solution in Visual Studio geöffnet
- [ ] Solution Properties打开 (Rechtsklick → Properties)
- [ ] "Multiple startup projects" ausgewählt
- [ ] "Allow multiple startup projects" aktiviert
- [ ] BAML.Api → Action: **Start**
- [ ] BAML.WebApp → Action: **Start**
- [ ] OK geklickt
- [ ] F5 gedrückt
- [ ] Beide Prozesse starten
- [ ] WebApp im Browser öffnet sich
- [ ] API ist erreichbar

---

## 🎯 Empfohlene Workflow

### Für normales Debugging:
```
BAML.Api      → Start
BAML.WebApp   → Start
```

### Nur API testen:
```
BAML.Api      → Start
BAML.WebApp   → None
```

### Nur UI entwickeln:
```
BAML.Api      → None (API läuft schon)
BAML.WebApp   → Start
```

---

**Fertig!** Jetzt kannst du beide Projekte mit F5 starten. 🚀
