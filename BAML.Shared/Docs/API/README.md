# BAML API Documentation

**Bio-Acoustics Machine Learning** - REST API Referenz

## 🌐 Base URL

```
http://localhost:8431
```

## 📚 Interactive Documentation

- **Scalar UI**: http://localhost:8431/scalar
- **OpenAPI Spec**: http://localhost:8431/openapi/v1.json

---

## 🔌 Endpoints

### Media

#### List Media
```http
GET /Media?type={type}
```

**Parameter:**
- `type` (optional): "audio" oder "image"

**Response:**
```json
[
  {
    "id": "guid",
    "name": "string",
    "mediaType": "audio|image",
    ...
  }
]
```

#### Get Media Info
```http
GET /Media/{id}
```

#### Get Media Data
```http
GET /Media/{id}/data
```

#### Upload Media
```http
POST /Media/upload
Content-Type: multipart/form-data
```

**Form Data:**
- `file`: Datei (audio oder image)

**Response:**
```json
{
  "id": "guid",
  "name": "string",
  "mediaType": "audio|image"
}
```

#### Delete Media
```http
DELETE /Media/{id}
```

---

### ONNX Model

#### List Repositories
```http
GET /api/OnnxModel/repositories
```

**Response:**
```json
[
  {
    "modelId": "string",
    "modelRepoPath": "string",
    "weightsFilesCount": 1,
    "configFilesCount": 0,
    "isLoaded": false,
    "loadedSessionCount": 0
  }
]
```

#### Get Repository Details
```http
GET /api/OnnxModel/repositories/{repoId}
```

#### Load Repository
```http
POST /api/OnnxModel/repositories/{repoId}/load
Content-Type: application/json
```

**Request:**
```json
{
  "modelRepoId": "string",
  "preferredProvider": "DirectML|CPU",
  "loadTokenizer": true,
  "deviceId": 0
}
```

#### Unload Repository
```http
POST /api/OnnxModel/repositories/{repoId}/unload
```

#### List Sessions
```http
GET /api/OnnxModel/sessions
```

---

### Audio Inference

#### Run Inference
```http
POST /api/AudioInference/run
Content-Type: application/json
```

**Request:**
```json
{
  "audioId": "guid",
  "sessionId": "guid (optional)",
  "feature": "LogMel|Mel|Mfcc",
  "targetSampleRate": 32000,
  "numMelBands": 128,
  "numMfccCoefficients": 13,
  "fftSize": 2048,
  "hopLength": 512,
  "floorDb": -80,
  "channels": 1,
  "transpose": false,
  "fixedFeatureLength": 96,
  "maxFrames": 0,
  "mono": true,
  "normalize": true
}
```

**Response:**
```json
{
  "sessionId": "guid",
  "durationMs": 123,
  "outputNames": ["output"],
  "outputs": {
    "output": {
      "shape": [1, 96, 128],
      "elementType": "Single",
      "data": "base64..."
    }
  }
}
```

#### Inspect Audio
```http
POST /api/AudioInference/inspect
Content-Type: application/json
```

**Request:** Identisch zu Run Inference

**Response:** Tensor-Layout-Informationen

---

### DirectML

#### Initialize
```http
POST /api/DirectMl/initialize
```

#### Get Devices
```http
GET /api/DirectMl/devices
```

**Response:**
```json
[
  {
    "name": "string",
    "vendor": "string",
    "providerType": "DirectML|CPU",
    "memoryMB": 8192,
    "isInitialized": true
  }
]
```

#### Delete All Sessions
```http
DELETE /api/DirectMl/sessions
```

---

## 🔗 SignalR

### LogHub

**Endpoint:** `/hubs/log`

**Events:**
- `LogWritten(DateTime timestamp, string line)`

**Verwendung:**
```javascript
const connection = new signalR.HubConnectionBuilder()
    .withUrl("http://localhost:8431/hubs/log")
    .build();

connection.on("LogWritten", (timestamp, line) => {
    console.log(timestamp, line);
});

await connection.start();
```

---

## 📊 Response Codes

| Code | Bedeutung |
|------|-----------|
| 200 | OK |
| 201 | Created |
| 400 | Bad Request |
| 404 | Not Found |
| 500 | Internal Server Error |

---

## 🔐 Authentication

**Aktuell:** Keine Authentifizierung implementiert

**Geplant:** JWT-based Authentication

---

## 📝 Beispiele

### Audio hochladen und Inferenz ausführen

```bash
# 1. Audio hochladen
curl -X POST http://localhost:8431/Media/upload \
  -F "file=@birdsong.wav"

# Response: { "id": "abc-123", ... }

# 2. Model laden
curl -X POST http://localhost:8431/api/OnnxModel/repositories/birdnet-v3/load \
  -H "Content-Type: application/json" \
  -d '{"modelRepoId":"birdnet-v3","preferredProvider":"DirectML"}'

# 3. Inferenz ausführen
curl -X POST http://localhost:8431/api/AudioInference/run \
  -H "Content-Type: application/json" \
  -d '{
    "audioId": "abc-123",
    "feature": "LogMel",
    "targetSampleRate": 32000,
    "numMelBands": 128
  }'
```

---

## 🔗 Verwandte Dokumentation

- [Architecture](../Architecture/README.md)
- [Features](../Features/README.md)
- [Development](../Development/README.md)

---

**Letzte Aktualisierung:** 31. Dezember 2026