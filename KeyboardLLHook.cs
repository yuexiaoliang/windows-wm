using System.Runtime.InteropServices;

namespace WindowsWM;

public sealed class KeyboardLLHook : IDisposable
{
    public event Action? Pressed;

    private delegate nint LowLevelKeyboardProc(int nCode, nint wParam, nint lParam);

    private nint _hookId;
    private static LowLevelKeyboardProc? _proc;
    private readonly uint _targetVKey;
    private readonly bool _ctrlRequired;
    private readonly bool _altRequired;
    private readonly bool _shiftRequired;
    private readonly bool _winRequired;

    private static readonly HashSet<uint> _pressedKeys = new();
    private readonly System.Windows.Forms.Timer _actionTimer;

    public KeyboardLLHook(HotkeyConfig config)
    {
        _targetVKey = ParseKey(config.Key);
        _ctrlRequired = config.Modifiers.Contains("Ctrl", StringComparer.OrdinalIgnoreCase);
        _altRequired = config.Modifiers.Contains("Alt", StringComparer.OrdinalIgnoreCase);
        _shiftRequired = config.Modifiers.Contains("Shift", StringComparer.OrdinalIgnoreCase);
        _winRequired = config.Modifiers.Contains("Win", StringComparer.OrdinalIgnoreCase)
                    || config.Modifiers.Contains("Windows", StringComparer.OrdinalIgnoreCase);

        _actionTimer = new System.Windows.Forms.Timer { Interval = 50 };
        _actionTimer.Tick += (_, _) =>
        {
            _actionTimer.Stop();
            // Release any keys still tracked as pressed to prevent stuck modifier state
            foreach (var vk in _pressedKeys.ToArray())
            {
                keybd_event((byte)vk, 0, KEYEVENTF_KEYUP, 0);
            }
            _pressedKeys.Clear();
            Pressed?.Invoke();
        };

        _proc = HookCallback;
        _hookId = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(null), 0);
        if (_hookId == 0)
        {
            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error(), "Failed to set keyboard LL hook.");
        }
    }

    private nint HookCallback(int nCode, nint wParam, nint lParam)
    {
        if (nCode >= 0)
        {
            var kbd = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
            uint vk = kbd.vkCode;
            uint msg = (uint)wParam;
            bool isKeyDown = msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN;
            bool isKeyUp = msg == WM_KEYUP || msg == WM_SYSKEYUP;

            if (isKeyDown)
                _pressedKeys.Add(vk);
            else if (isKeyUp)
                _pressedKeys.Remove(vk);

            if (vk == _targetVKey && isKeyDown)
            {
                bool ctrl = _pressedKeys.Contains(0x11) || _pressedKeys.Contains(0xA2) || _pressedKeys.Contains(0xA3);
                bool alt = _pressedKeys.Contains(0x12) || _pressedKeys.Contains(0xA4) || _pressedKeys.Contains(0xA5);
                bool shift = _pressedKeys.Contains(0x10) || _pressedKeys.Contains(0xA0) || _pressedKeys.Contains(0xA1);
                bool win = _pressedKeys.Contains(0x5B) || _pressedKeys.Contains(0x5C);

                bool match = ctrl == _ctrlRequired && alt == _altRequired
                          && shift == _shiftRequired && win == _winRequired;

                if (match && !_actionTimer.Enabled)
                {
                    _actionTimer.Start();
                    // Swallow the target key so Sunlogin never receives it
                    return 1;
                }
            }
        }

        return CallNextHookEx(_hookId, nCode, wParam, lParam);
    }

    public void Dispose()
    {
        _actionTimer.Stop();
        _actionTimer.Dispose();

        if (_hookId != 0)
        {
            UnhookWindowsHookEx(_hookId);
            _hookId = 0;
        }
        _proc = null;
        _pressedKeys.Clear();
    }

    private static uint ParseKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Hotkey key cannot be empty.", nameof(key));

        if (key.Length == 1 && char.IsLetterOrDigit(key[0]))
            return char.ToUpperInvariant(key[0]);

        return key.ToUpperInvariant() switch
        {
            "F1" => 0x70, "F2" => 0x71, "F3" => 0x72, "F4" => 0x73,
            "F5" => 0x74, "F6" => 0x75, "F7" => 0x76, "F8" => 0x77,
            "F9" => 0x78, "F10" => 0x79, "F11" => 0x7A, "F12" => 0x7B,
            "ESC" or "ESCAPE" => 0x1B,
            "TAB" => 0x09,
            "SPACE" => 0x20,
            "ENTER" or "RETURN" => 0x0D,
            "BACK" or "BACKSPACE" => 0x08,
            "INSERT" => 0x2D,
            "DELETE" => 0x2E,
            "HOME" => 0x24,
            "END" => 0x23,
            "PAGEUP" => 0x21,
            "PAGEDOWN" => 0x22,
            "UP" => 0x26,
            "DOWN" => 0x28,
            "LEFT" => 0x25,
            "RIGHT" => 0x27,
            "PRINT" or "PRINTSCREEN" => 0x2C,
            "PAUSE" or "BREAK" => 0x13,
            "CAPSLOCK" => 0x14,
            "NUMLOCK" => 0x90,
            "SCROLLLOCK" => 0x91,
            "NUMPAD0" => 0x60, "NUMPAD1" => 0x61, "NUMPAD2" => 0x62,
            "NUMPAD3" => 0x63, "NUMPAD4" => 0x64, "NUMPAD5" => 0x65,
            "NUMPAD6" => 0x66, "NUMPAD7" => 0x67, "NUMPAD8" => 0x68,
            "NUMPAD9" => 0x69,
            "MULTIPLY" => 0x6A,
            "ADD" => 0x6B,
            "SEPARATOR" => 0x6C,
            "SUBTRACT" => 0x6D,
            "DECIMAL" => 0x6E,
            "DIVIDE" => 0x6F,
            "SEMICOLON" or "OEM1" => 0xBA,
            "SLASH" or "OEM2" => 0xBF,
            "TILDE" or "GRAVE" or "OEM3" => 0xC0,
            "LBRACKET" or "OEM4" => 0xDB,
            "BACKSLASH" or "OEM5" => 0xDC,
            "RBRACKET" or "OEM6" => 0xDD,
            "QUOTE" or "APOSTROPHE" or "OEM7" => 0xDE,
            _ => (uint)key.ToUpperInvariant()[0],
        };
    }

    private const int WH_KEYBOARD_LL = 13;
    private const uint WM_KEYDOWN = 0x0100;
    private const uint WM_KEYUP = 0x0101;
    private const uint WM_SYSKEYDOWN = 0x0104;
    private const uint WM_SYSKEYUP = 0x0105;

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT
    {
        public uint vkCode;
        public uint scanCode;
        public uint flags;
        public uint time;
        public nint dwExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern nint SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, nint hmod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnhookWindowsHookEx(nint hhk);

    [DllImport("user32.dll")]
    private static extern nint CallNextHookEx(nint hhk, int nCode, nint wParam, nint lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern nint GetModuleHandle(string? lpModuleName);

    [DllImport("user32.dll")]
    private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, nint dwExtraInfo);

    private const uint KEYEVENTF_KEYUP = 0x0002;
}
