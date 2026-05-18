# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

**Windows WM** — lightweight Windows window management utility that hides/shows a target window via global hotkey. .NET 8.0, headless background process with no UI/tray icon.

## Build & Run

```bash
dotnet build                    # debug build
dotnet build -c Release          # release build
dotnet run                       # start the service
./bin/Release/net8.0-windows/Windows\ WM.exe --action start|stop|restart   # control via shortcuts
```

Output goes to `bin/Release/net8.0-windows/`. `bin/` and `obj/` are gitignored.

## Architecture

Each component is a standalone class in the `WindowsWM` namespace, wired together in `Program.cs`:

| File | Role |
|------|------|
| `Program.cs` | Entry point, wires components, handles `--action` CLI args and system events |
| `AppConfig.cs` | Configuration model + loader; config stored in `%APPDATA%\WindowsWM\config.json` with migration from old exe-dir location |
| `InstanceManager.cs` | Single-instance enforcement via named mutex + start/stop/restart helpers |
| `KeyboardHook.cs` | Global hotkey via Raw Input API (`WM_INPUT` + `RIDEV_INPUTSINK`), message-only window |
| `WindowFinder.cs` | Win32 `EnumWindows` — matches by process name, window title, or class name |
| `WindowManager.cs` | Hide/show/toggle via `ShowWindow`/`SetForegroundWindow`/`SetWindowPos`/`SendMessage` |
| `FocusMonitor.cs` | Optional timer-based focus watcher — auto-hides target window when it loses foreground |
| `WindowManager.InitAutoClose()` | Optional timer — closes/kills target window after N minutes of being hidden |

### Key flows

1. **Startup** → acquire mutex → load config → find & hide target → register keyboard hook → start focus monitor → `Application.Run()`
2. **Hotkey press** → `KeyboardHook.Pressed` → find current window → toggle hide/show
3. **Session lock** → auto-hide target window
4. **Focus lost** (if enabled) → hide target with 5s grace period after show
5. **Auto-close** (if enabled) → kill target process after configured minutes hidden

## Configuration

Stored in `%APPDATA%\WindowsWM\config.json`:

```json
{
  "hotkey": { "key": "F12", "modifiers": ["Ctrl", "Alt"] },
  "targetWindow": { "matchBy": "processName", "value": "notepad.exe" },
  "autoHideOnFocusLost": false,
  "autoCloseAfterMinutes": 0
}
```

`autoCloseAfterMinutes: 0` = disabled. `autoHideOnFocusLost: true` starts the focus monitor.

## Important implementation details

- `WindowManager.ShowWindow` restores via `SendMessage(WM_SYSCOMMAND, SC_RESTORE)` before `SetForegroundWindow` — handles fullscreen/minimized windows
- Thread input attachment (`AttachThreadInput`) bypasses Windows foreground lock
- `FocusMonitor.PostShow()` must be called after showing to set a 5-second grace period before auto-hide triggers
- Config load silently falls back to defaults on parse errors — no user notification
- No logging framework — debug logging uses ad-hoc `File.AppendAllText` to `%APPDATA%\WindowsWM\debug.log`
