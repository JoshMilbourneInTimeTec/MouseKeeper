# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

MouseKeeper is a .NET 8 Windows Forms tray application that prevents Windows from going to sleep by monitoring user idle time and performing subtle mouse movements when the idle threshold is reached. It also includes an optional "Keep Teams Active" feature that maintains Microsoft Teams availability status by performing periodic mouse movements (enabled by default).

### Features

- **Sleep Prevention**: Prevents system sleep and display timeout using Win32 `SetThreadExecutionState` API
- **Keep Teams Active**: Optional feature that performs subtle mouse movements every 2.5 minutes to keep Teams status as "Available"
  - Automatically pauses when Windows is locked (allows Teams to show "Away")
  - Resumes when Windows is unlocked
  - Can be toggled on/off via tray menu
  - Preference persists across application restarts
- **System Tray Integration**: Left-click shows context menu (with 300ms delay before auto-close), right-click shows default menu
- **Configurable Startup**: Option to start application automatically with Windows

## Build and Run Commands

```bash
# Build the solution (from root directory)
dotnet build MouseKeeper.sln

# Build in Release mode
dotnet build MouseKeeper.sln -c Release

# Run the application
dotnet run --project MouseKeeper/MouseKeeper.csproj

# Clean build artifacts
dotnet clean MouseKeeper.sln
```

## Architecture

### Application Structure

- **Program.cs**: Entry point that initializes the Windows Forms application and launches `MouseKeeperTrayContext`
- **MouseKeeperTrayContext.cs**: Main application logic implementing `ApplicationContext` for a tray-only application (no main form)
- **awake.ico**: Icon displayed in the system tray

### Core Components

**MouseKeeperTrayContext**: This is the heart of the application and manages:
- System tray icon with context menu (left-click shows auto-closing menu with 300ms delay)
- Sleep prevention using Win32 `SetThreadExecutionState` API
- Optional Teams keep-alive feature with timer-based mouse jiggling (2.5 minute interval)
- Windows lock/unlock detection via `SystemEvents.SessionSwitch`
- Registry-based preference persistence for user settings
- Win32 P/Invoke calls for mouse cursor manipulation (`GetCursorPos`, `SetCursorPos`)

### Key Technical Details

1. **Sleep Prevention**: Uses Win32 API `SetThreadExecutionState` with `ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED` flags
2. **Keep Teams Active Feature**:
   - Timer interval: 2.5 minutes (150,000 ms)
   - Mouse movement: 2-3 pixel jiggle (varying direction to avoid detection patterns)
   - Uses P/Invoke `GetCursorPos` and `SetCursorPos` for cursor manipulation
   - Automatically pauses on Windows lock, resumes on unlock
   - Preference stored in registry: `HKEY_CURRENT_USER\Software\MouseKeeper\KeepTeamsActive` (DWORD)
3. **Context Menu Auto-Close**:
   - Timer-based approach checks if mouse is outside menu bounds
   - 300ms delay before checking to prevent accidental closure
   - Uses `Cursor.Position` and `Rectangle.Contains()` for boundary detection
4. **Windows Session Events**: Subscribes to `Microsoft.Win32.SystemEvents.SessionSwitch` for lock/unlock detection
5. **No Main Window**: Application runs entirely in system tray using `ApplicationContext` pattern
6. **Resource Management**: Properly unsubscribes from static events and disposes timers to prevent memory leaks

### Important Implementation Notes

- The application targets `.NET 8` with `net8.0-windows` framework
- Requires Windows Forms (`UseWindowsForms` enabled)
- Icon file must be copied to output directory (configured in .csproj)
- **Build Issues**: Clean `obj` and `bin` directories if experiencing build cache issues: `rm -rf obj bin && dotnet build`
- **Menu Close Behavior**: Left-click context menu auto-closes after detecting mouse outside bounds (300ms delay prevents accidental closure)
- **Memory Leak Prevention**: Critical to unsubscribe from `SystemEvents.SessionSwitch` static event in cleanup
- **Timer Disposal**: All timers (`_activityTimer`, `closeTimer`) must be properly disposed to prevent resource leaks
- **Registry Keys Used**:
  - Startup: `HKEY_CURRENT_USER\SOFTWARE\Microsoft\Windows\CurrentVersion\Run`
  - Preferences: `HKEY_CURRENT_USER\Software\MouseKeeper`
- **Default Behaviors**:
  - Keep Teams Active: **Enabled by default** on first run (registry value defaults to 1)
  - Start with Windows: Disabled by default
  - Tray tooltip updates dynamically based on feature state
