# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

**Windows WM** — lightweight Windows window management utility that hides/shows a target window via global hotkey. .NET 8.0, headless background process with no UI/tray icon.

## Build & Run

```bash
dotnet build                    # debug build
dotnet build -c Release          # release build
dotnet run                       # start the service
./output/Windows\ WM.exe --action start|stop|restart   # control via shortcuts
```

Output goes to `output/` (configured in `.csproj`). `output/` and `obj/` are gitignored. The build also runs `CreateShortcuts.ps1` to generate `.lnk` shortcuts in the output directory.

## Architecture

Each component is a standalone class in the `WindowsWM` namespace, wired together in `Program.cs`:

| File | Role |
|------|------|
| `Program.cs` | Entry point, wires components, handles `--action` CLI args, session switch events, and auto-start registry |
| `AppConfig.cs` | Configuration model + loader; config stored in `%APPDATA%\WindowsWM\config.json` with migration from old exe-dir location |
| `InstanceManager.cs` | Single-instance enforcement via named mutex + start/stop/restart helpers |
| `KeyboardLLHook.cs` | **Global hotkey via `WH_KEYBOARD_LL`** (low-level keyboard hook). Replaced Raw Input because Raw Input is blocked by fullscreen Sunlogin |
| `WindowFinder.cs` | Win32 `EnumWindows` — matches by process name, window title, or class name |
| `WindowManager.cs` | Hide/show/toggle via `ShowWindow`/`SetForegroundWindow`/`SetWindowPos`/`SendMessage`; auto-close timer |
| `FocusMonitor.cs` | WinEvent hooks (`EVENT_SYSTEM_MINIMIZESTART`, `EVENT_OBJECT_LOCATIONCHANGE`) + 500ms poll timer — auto-hides on minimize and on **exit from fullscreen** |
| `FullscreenDetector.cs` | `GetWindowRect` vs `MonitorFromWindow` + `GetMonitorInfo` for geometry-based fullscreen detection; also style/placement checks |
| `WindowClicker.cs` | Programmatic mouse click at coordinates relative to window top-right; finds `FLUTTERVIEW` child for Flutter apps |

### Key flows

1. **Startup** → acquire mutex → load config → set auto-start registry → find & hide target → register LL keyboard hook → start focus monitor → `Application.Run()`
2. **Hotkey press** → `KeyboardLLHook.Pressed` → find current window → toggle hide/show → if was hidden and not fullscreen, click fullscreen button
3. **Session lock** → auto-hide target window
4. **Minimized** (WinEvent) → hide target if window is minimized
5. **Fullscreen exit** (WinEvent + poll) → auto-hide target if it leaves fullscreen
6. **Auto-close** (if enabled) → kill target process after configured minutes hidden

## Configuration

Stored in `%APPDATA%\WindowsWM\config.json`:

```json
{
  "hotkey": { "key": "F12", "modifiers": ["Ctrl", "Alt"] },
  "targetWindow": { "matchBy": "processName", "value": "notepad.exe" },
  "autoCloseAfterMinutes": 0,
  "autoStartOnBoot": false
}
```

| Field | Description | Default |
|-------|-------------|---------|
| `hotkey.key` | Main key name (F1-F12, letters, Escape, etc.) | `"F12"` |
| `hotkey.modifiers` | Modifier keys: `Ctrl`, `Alt`, `Shift`, `Win` | `["Ctrl", "Alt"]` |
| `targetWindow.matchBy` | `processName`, `windowTitle`, `windowClass` | `"processName"` |
| `targetWindow.value` | Match value | `""` |
| `autoCloseAfterMinutes` | Kill window after N minutes hidden (0 = disabled) | `0` |
| `autoStartOnBoot` | Register in `HKCU\...\Run` for startup | `false` |
| `autoFullscreenOnShow` | Trigger fullscreen when showing a hidden window | `true` |
| `autoHideOnFullscreenExit` | Hide window when it exits fullscreen | `true` |

## Important implementation details

- **No logging framework** — `Logger.cs` was removed. Do not add logging back unless explicitly requested.
- `KeyboardLLHook` tracks modifier state with a `HashSet<uint>` inside the hook callback because `GetAsyncKeyState` returns false when the target app (Sunlogin) is fullscreen. It must handle left/right-specific VK codes: `0xA2`/`0xA3` (Ctrl), `0xA4`/`0xA5` (Alt), `0xA0`/`0xA1` (Shift).
- `WindowManager.ShowWindow` restores via `SendMessage(WM_SYSCOMMAND, SC_RESTORE)` before `SetForegroundWindow` — handles fullscreen/minimized windows
- Thread input attachment (`AttachThreadInput`) bypasses Windows foreground lock; `SetWindowPos` with `HWND_TOPMOST` then `HWND_NOTOPMOST` forces Z-order
- Config load silently falls back to defaults on parse errors — no user notification
- `autoStartOnBoot` writes to `HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Run` with the exe path
- `WindowClicker.ClickAtTopRight` finds a `FLUTTERVIEW` child window (for Flutter desktop apps like Sunlogin) via `EnumChildWindows`, then clicks at `rect.right - offsetX, rect.top + offsetY`. These coordinates are stable across window moves/resizes.
- `FullscreenDetector.GetFullscreenStates` returns `(byGeometry, byStyle, byBorderless, byPlacement)`; only `byGeometry` (window rect == monitor rect) is reliable for Sunlogin
