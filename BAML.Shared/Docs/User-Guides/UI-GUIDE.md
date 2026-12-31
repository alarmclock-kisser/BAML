# BAML UI Guide

**Bio-Acoustics Machine Learning** - User Interface Guide

## 🎨 Overview

The BAML WebApp uses a modern Material Design UI with MudBlazor components.

---

## 📐 Layout Structure

```
┌─────────────────────────────────────────┐
│  AppBar (BAML - Bio-Acoustics ML)      │
├──────────┬──────────────────────────────┤
│          │                              │
│  Log     │      Main Content            │
│  Sidebar │      (Page Content)          │
│          │                              │
│  (Left)  │                              │
│          │                              │
└──────────┴──────────────────────────────┘
```

### Components

1. **AppBar** (Top)
   - Menu button (hamburger icon)
   - Title: "BAML - Bio-Acoustics Machine Learning"
   - Settings button (right)

2. **Navigation Drawer** (Left, temporary)
   - Opens with menu button
   - Contains: Home, Media Library, ONNX Models, Inference, Devices

3. **Log Sidebar** (Left, resizable)
   - Fixed position on left edge
   - Resizable via drag handle
   - Shows API and Frontend logs
   - Toggle with bug icon (bottom left)

4. **Main Content** (Center)
   - Page content
   - Responsive container

---

## 🎛️ Log Sidebar Features

### Controls (Top)

| Button | Function |
|--------|----------|
| **API Logs** | Switch to server logs |
| **Frontend Logs** | Switch to client logs |
| **Copy** | Copy all logs to clipboard |
| **Clear** | Clear log view |
| **Word Wrap** | Toggle word wrapping |
| **Arrow Down** | Scroll to bottom |

### Status Indicator

- **Green chip**: Connected to SignalR
- **Red chip**: Disconnected

### Footer

- **Auto-Scroll toggle**: Automatically scroll to bottom
- **Close button**: Collapse sidebar

---

## 🔄 Resizing the Sidebar

1. **Hover** over the right edge of the sidebar
2. **Cursor** changes to left-right arrow (↔)
3. **Click and drag** to resize
4. **Minimum width**: 200px
5. **Maximum width**: 600px

---

## 📱 Navigation

### Menu Button (Hamburger Icon)

- **Location**: Top left in AppBar
- **Function**: Opens navigation drawer
- **Drawer contains**:
  - Home
  - Media Library
  - ONNX Models
  - Inference
  - Devices

### Direct Navigation

- **Home**: `/`
- **Media Library**: `/media`
- **ONNX Models**: `/models`
- **Inference**: `/inference`
- **Devices**: `/devices`

---

## 🎨 Theme

### Colors

- **Primary**: Blue (#1976d2)
- **Background**: Dark (#1e1e1e for sidebar)
- **Text**: Light gray (#d4d4d4)
- **Accent**: Blue (#007acc)

### Fonts

- **UI**: Roboto (Material Design)
- **Logs**: Consolas/Courier (Monospace)

---

## 🚀 Quick Start

### 1. Open WebApp

Navigate to: **http://localhost:8432**

### 2. Open Log Sidebar

Click the **bug icon** in the bottom left corner.

### 3. View Logs

- **API Logs**: Server-side logs
- **Frontend Logs**: Client-side logs

### 4. Resize Sidebar

Drag the right edge to resize.

### 5. Toggle Auto-Scroll

Use the toggle in the footer to enable/disable auto-scroll.

---

## 📊 Page Overview

### Home (`/`)

- Welcome message
- Quick access cards:
  - Media Library
  - ONNX Models
  - Inference
- Quick action buttons

### Media Library (`/media`)

- Upload audio/image files
- Filter by type (All, Audio, Images)
- Table with media list
- Delete media items

### ONNX Models (`/models`)

- List model repositories
- Load/unload models
- View model status
- Refresh button

### Inference (`/inference`)

- Select audio file
- Select session (optional)
- Configure parameters:
  - Feature type (LogMel, Mel, MFCC)
  - Sample rate
  - Mel bands
  - FFT size
  - Hop length
  - Mono/Normalize toggles
- Run inference
- View results

### Devices (`/devices`)

- List ONNX execution devices
- View device information:
  - Name
  - Vendor
  - Provider
  - Memory
  - Status

---

## 🔧 Troubleshooting

### Sidebar not visible

1. Click the bug icon in bottom left
2. Check if sidebar is collapsed
3. Refresh page

### Logs not appearing

1. Check connection status (green/red chip)
2. Ensure API is running
3. Check browser console for errors

### Resize not working

1. Hover over right edge
2. Look for left-right cursor
3. Click and drag

### Menu button not working

1. Check browser console
2. Ensure MudBlazor is loaded
3. Refresh page

---

## 🎯 Best Practices

### Log Viewing

1. **Use Auto-Scroll** for real-time monitoring
2. **Switch between API/Frontend** logs as needed
3. **Clear logs** periodically to reduce memory
4. **Copy logs** for debugging sessions

### Navigation

1. **Use menu** for quick navigation
2. **Use direct URLs** for bookmarks
3. **Use browser back/forward** buttons

### Performance

1. **Close sidebar** when not needed
2. **Clear logs** regularly
3. **Limit log entries** (automatic, 1000 max)

---

## 📚 Related Documentation

- [WebApp README](WebApp-README.md)
- [Features](../Features/README.md)
- [API Documentation](../API/README.md)

---

**Last Updated:** December 31, 2026