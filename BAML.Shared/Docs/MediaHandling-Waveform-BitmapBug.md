# Bug Report: `GenerateWaveformImageAsync` returns an `ImageObj` whose Bitmap is unusable with GDI+

**Package:** `alarmclock-kisser.MediaHandling` 1.4.0 (net10.0-windows) — **fixed in 1.4.1**
**Method:** `AudioObj.GenerateWaveformImageAsync(int width, int height, int samplesPerPixel, double offsetTime, bool drawSeparateChannels, string graphColor, string backColor, int maxWorkers)`

## Observed Behavior

The method completes without throwing and reports success internally
(`"Waveform image generated: 1400x500, 1400 columns, 1 channel(s)"`), but the returned
`ImageObj.Img` (System.Drawing.Bitmap) is **invalid for every GDI+ operation**:

```
System.ArgumentException: Parameter is not valid.
   at Windows.Win32.Graphics.GdiPlus.StatusExtensions.ThrowIfFailed(Status status)
   at System.Drawing.Image.get_Width()
```

All of the following fail with the same exception:

- `imageObj.Img.Width` / `imageObj.Img.Height` (even reading properties!)
- `imageObj.Img.Save(stream, ImageFormat.Png)`
- `imageObj.GetBytesAsync()`
- `imageObj.GetImageAsFileFormatAsync(ImageFormat.Png)`
- `Graphics.DrawImage(imageObj.Img, ...)` (source bitmap unreadable)

## Reproduction

1. Import a WAV file (e.g. 32 kHz mono, ~2 minutes).
2. Call `GenerateWaveformImageAsync(1400, 500, 1, 0.0, false, null, null, 4)`.
3. Access any GDI+ member of the returned `ImageObj.Img` → `ArgumentException: Parameter is not valid.`

Happens deterministically for every audio file tested (mono and multi-channel, various sample rates).

## Analysis / Likely Cause

The GDI+ status check fails on the **first access**, which means the underlying HBITMAP is
already invalid when the method returns. Typical causes:

1. **`Image.FromStream` / `Bitmap.FromStream` over a disposed stream.** GDI+ keeps a lazy
   dependency on the source stream; if the MemoryStream is disposed before the image is
   returned (e.g. inside a `using` block in the generation pipeline), every subsequent
   operation throws "Parameter is not valid."
2. **Bitmap backed by unmanaged memory** (`ImageObj.Pointer` suggests pointer-based
   storage) whose buffer is freed/reallocated after generation, leaving a dangling handle.

## Expected Behavior

The returned `ImageObj.Img` must support standard GDI+ operations
(`Width`, `Height`, `Save`, `DrawImage`), and `GetBytesAsync()` /
`GetImageAsFileFormatAsync()` must return valid PNG/BMP bytes.

## Workaround Used in BAML

Until fixed, the BAML API controller re-renders the waveform directly from
`AudioObj.Data` (float samples) into a fresh 24bpp Bitmap and saves it as PNG,
bypassing the broken `ImageObj` entirely.