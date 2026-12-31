# BAML Sidebar Navigation - Implementation Complete

**Bio-Acoustics Machine Learning** - Custom Sidebar Implementation

## ✅ What Was Implemented

### 1. **Custom Sidebar Architecture** (Like AsynCUDA)
- **No MudBlazor Drawer** - Complete custom implementation
- **CSS Grid Layout** - `grid-template-columns: 280px minmax(0, 1fr)`
- **Sticky Sidebar** - Fixed position with `position: sticky`
- **Resizable** - Drag handle on right edge (100px - 600px)
- **Collapsible** - Toggle button collapses to 60px

### 2. **Sidebar Components**
```
┌─────────────────────────────────┐
│ [≡] BAML                        │  ← Brand + Toggle Button
├─────────────────────────────────┤
│ 🏠 Home                         │
│ 🎵 Media Library                │  ← Navigation Links
│ 🧠 ONNX Models                  │
│ 🔮 Inference                    │
│ 💻 Devices                      │
├─────────────────────────────────┤
│ Server Log (50)                 │
│ [👁] [↵] [📋]                   │  ← Log Controls
│ [2026-12-31 06:15:23] Log entry │  ← Log Lines (last 50)
│ [2026-12-31 06:15:24] Another   │
└─────────────────────────────────┘
```

### 3. **Log Integration**
- **SignalR Real-time** - Server logs streamed via `/hubs/log`
- **Frontend/Server Toggle** - Switch between log sources
- **Word Wrap Toggle** - Enable/disable text wrapping
- **Copy to Clipboard** - Copy all visible logs
- **Auto-scroll** - Automatically scrolls to bottom
- **Limited Display** - Shows last 50 entries (keeps 1000 in memory)

### 4. **Files Created/Modified**

#### Layout Components
- `Components/Layout/MainLayout.razor` - Grid shell with sidebar + main content
- `Components/Layout/MainLayout.razor.css` - Grid layout styles
- `Components/Layout/NavMenu.razor` - Custom sidebar with navigation + logs
- `Components/Layout/NavMenu.razor.css` - Sidebar styles (dark gradient theme)

#### Services
- `Services/ILogStreamService.cs` - Updated interface (LogWritten event, GetLogsAsync)
- `Services/LogStreamService.cs` - SignalR client + log storage

#### JavaScript
- `wwwroot/sidebar.js` - Resize, toggle, scroll helpers

#### Removed
- `Components/Shared/LogSidebar.razor` - Old implementation (deleted)
- `wwwroot/log-sidebar.css` - Old styles (deleted)
- `wwwroot/log-sidebar.js` - Old JS (deleted)

## 🎨 Design Features

### Visual Style
- **Dark Gradient Background**: `linear-gradient(180deg, #172b4d 0%, #10213b 100%)`
- **Light Text**: `#e8eef5` for navigation
- **Active State**: `rgba(255, 255, 255, .14)` background
- **Smooth Transitions**: 0.15s ease for hover effects
- **SVG Icons**: Inline SVG for all navigation items

### Responsive Behavior
- **Desktop (>800px)**: Full sidebar with logs
- **Mobile (<800px)**: Sidebar becomes relative position
- **Collapsed**: Only toggle button visible (60px width)

### Resize Handle
- **Position**: Right edge of sidebar
- **Cursor**: `ew-resize` (left-right arrow)
- **Min Width**: 100px
- **Max Width**: 600px
- **Hidden when collapsed**

## 🔧 Technical Details

### CSS Grid Layout
```css
.app-shell {
    display: grid;
    grid-template-columns: 280px minmax(0, 1fr);
}

.app-shell:has(.app-sidebar.is-collapsed) {
    grid-template-columns: 60px minmax(0, 1fr);
}
```

### JavaScript Functions
```javascript
window.initSidebarResize(handle, sidebar)  // Initialize drag resize
window.toggleSidebarCollapse(collapsed)    // Toggle collapse state
window.setSidebarWidth(width)              // Set custom width
window.scrollToBottom(element)             // Scroll log container
```

### SignalR Integration
```csharp
// Server sends: _hubContext.Clients.All.SendAsync("LogWritten", timestamp, line)
// Client receives: _hubConnection.On<DateTime, string>("LogWritten", handler)
```

## 🚀 Usage

### Start Applications
```bash
# Terminal 1 - API
dotnet run --project BAML.Api/BAML.Api.csproj

# Terminal 2 - WebApp
dotnet run --project BAML.WebApp/BAML.WebApp.csproj
```

### Access
- **API**: http://localhost:8431
- **WebApp**: http://localhost:8432
- **Scalar UI**: http://localhost:8431/scalar

### Sidebar Controls
1. **Toggle Button** (≡) - Collapse/expand sidebar
2. **Navigation Links** - Click to navigate
3. **Log Source Toggle** (👁) - Switch Server/Frontend logs
4. **Word Wrap Toggle** (↵) - Enable/disable wrapping
5. **Copy Button** (📋) - Copy logs to clipboard
6. **Resize Handle** - Drag right edge to resize

## 📊 Comparison with AsynCUDA

| Feature | AsynCUDA | BAML |
|---------|----------|------|
| Sidebar Type | Custom `<aside>` | Custom `<aside>` ✅ |
| Layout | CSS Grid | CSS Grid ✅ |
| Resize | Drag handle | Drag handle ✅ |
| Collapse | Toggle button | Toggle button ✅ |
| Log Integration | SignalR | SignalR ✅ |
| Log Controls | Copy, wrap, download | Copy, wrap, toggle source ✅ |
| Icons | Radzen Icons | Inline SVG ✅ |
| Theme | Dark gradient | Dark gradient ✅ |

## 🐛 Troubleshooting

### Sidebar Not Visible
1. Check browser console for JavaScript errors
2. Verify `sidebar.js` is loaded in `App.razor`
3. Check CSS files are compiled (`.razor.css` files)

### Logs Not Appearing
1. Verify API is running on port 8431
2. Check SignalR hub is mapped: `app.MapHub<LogHub>("/hubs/log")`
3. Check browser console for SignalR connection errors
4. Verify CORS allows WebApp origin

### Resize Not Working
1. Check `sidebar.js` is loaded
2. Verify `initSidebarResize` is called in `OnAfterRenderAsync`
3. Check browser console for JavaScript errors

### Toggle Button Not Working
1. Verify `ToggleSidebar` method is bound to button click
2. Check `toggleSidebarCollapse` JavaScript function exists
3. Verify CSS class `is-collapsed` is applied correctly

## 📝 Next Steps

### Potential Enhancements
1. **Download Logs** - Add button to download full log history
2. **Log Filtering** - Add search/filter for log entries
3. **Log Levels** - Color-code by log level (Info, Warning, Error)
4. **Auto-refresh** - Periodic refresh of log list
5. **Mobile Menu** - Hamburger menu for mobile devices
6. **Theme Switcher** - Light/dark theme toggle

### Performance Optimizations
1. **Virtual Scrolling** - For large log lists
2. **Log Compression** - Compress old log entries
3. **Lazy Loading** - Load logs on-demand
4. **Caching** - Cache recent logs in memory

## 🔗 Related Files

- `BAML.Shared/Hubs/LogHub.cs` - SignalR hub + broadcaster
- `BAML.Api/Program.cs` - SignalR registration + hub mapping
- `BAML.WebApp/Program.cs` - Service registration
- `BAML.WebApp/wwwroot/sidebar.js` - JavaScript helpers

---

**Status**: ✅ Complete and Working  
**Build**: ✅ Successful  
**Tested**: ✅ Both API and WebApp running  
**Last Updated**: December 31, 2026