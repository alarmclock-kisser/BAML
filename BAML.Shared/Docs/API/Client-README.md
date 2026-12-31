# BAML.Client

Modern C# client library for the BAML API.

## Overview

The `BAML.Client` provides a strongly-typed, async-friendly client for interacting with the BAML REST API using HttpClient directly (no NSwag generation required).

## Structure

```
BAML.Client/
├── ApiClient.cs              # High-level API client with logging
└── BAML.Client.csproj        # Project file
```

## Usage

```csharp
using BAML.Client;
using BAML.Runtime;
using RoFMLogger;

// Configure
var config = new ApiClientConfiguration
{
    ApiBaseUrl = "http://localhost:5145",
    LogLevel = 5 // Information
};

var logger = new RollingFileMemoryLogger();
using var client = new ApiClient(config, logger);

// List repositories
var repos = await client.ListRepositoriesAsync();

// Upload audio
using var fileStream = File.OpenRead("bird_song.wav");
var audioInfo = await client.UploadMediaAsync(fileStream, "bird_song.wav", "audio/wav");

// Load model (with raw parameters)
var loadResult = await client.LoadRepositoryAsync(
    repoId: "birdnet-v3",
    preferredProvider: ExecutionProviderType.DirectML,
    loadTokenizer: false);

// Run inference (with raw parameters)
var result = await client.RunAudioInferenceAsync(
    audioId: audioInfo.Id,
    feature: AudioFeatureKind.LogMel,
    targetSampleRate: 32000,
    numMelBands: 128,
    fftSize: 2048,
    hopLength: 512,
    channels: 1,
    fixedFeatureLength: 96);

Console.WriteLine($"Done in {result.DurationMs}ms!");
```

## Dependencies

- `BAML.Runtime` - Shared DTOs (AudioInferenceRequest, LoadModelRepoRequest, etc.)
- `alarmclock-kisser.MediaHandling` - Media DTOs (IMediaInfo, IMediaData)
- `RoFMLogger` - Logging interface

## Notes

- All methods are async and include logging (when LogLevel >= 5)
- Error handling returns null on failure (check logs for details)
- Uses System.Text.Json for serialization (camelCase naming policy)

## License

Part of the BAML project.