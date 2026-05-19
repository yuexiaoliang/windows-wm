using System.ComponentModel;
using System.Runtime.InteropServices;

namespace WindowsWM;

public sealed class KeyboardHook : IDisposable
{
    public event Action? Pressed;

    private const uint WM_INPUT = 0x00FF;
    private const uint RIDEV_INPUTSINK = 0x00000100;
    private const uint RIDEV_REMOVE = 0x00000001;
    private const uint RID_INPUT = 0x10000003;

    private readonly nint _hwnd;
    private static KeyboardHook? _instance;
    private static WndProc? _wndProc;

    private readonly uint _targetVKey;
    private readonly bool _ctrlRequired;
    private readonly bool _altRequired;
    private readonly bool _shiftRequired;
    private readonly bool _winRequired;

    public KeyboardHook(HotkeyConfig config)
    {
        _instance = this;

        _targetVKey = ParseKey(config.Key);
        _ctrlRequired = config.Modifiers.Contains("Ctrl", StringComparer.OrdinalIgnoreCase);
        _altRequired = config.Modifiers.Contains("Alt", StringComparer.OrdinalIgnoreCase);
        _shiftRequired = config.Modifiers.Contains("Shift", StringComparer.OrdinalIgnoreCase);
        _winRequired = config.Modifiers.Contains("Win", StringComparer.OrdinalIgnoreCase)
                    || config.Modifiers.Contains("Windows", StringComparer.OrdinalIgnoreCase);

        _wndProc = WindowProc;
        _hwnd = CreateMessageOnlyWindow();

        RegisterRawInputDevice();
    }

    private void RegisterRawInputDevice()
    {
        var rid = new RAWINPUTDEVICE
        {
            usUsagePage = 0x01,
            usUsage = 0x06,
            dwFlags = RIDEV_INPUTSINK,
            hwndTarget = _hwnd
        };

        if (!RegisterRawInputDevices(new[] { rid }, 1, (uint)Marshal.SizeOf<RAWINPUTDEVICE>()))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(),
                "Failed to register raw input device.");
        }
    }

    private static nint CreateMessageOnlyWindow()
    {
        string className = "WindowsWM_RawInput_" + Guid.NewGuid().ToString("N");
        nint hInstance = GetModuleHandle(null!);

        var wndClass = new WNDCLASSEXW
        {
            cbSize = (uint)Marshal.SizeOf<WNDCLASSEXW>(),
            lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_wndProc!),
            hInstance = hInstance,
            lpszClassName = className
        };

        ushort atom = RegisterClassExW(ref wndClass);
        if (atom == 0)
            throw new Win32Exception(Marshal.GetLastWin32Error());

        return CreateWindowExW(0, className, null, 0, 0, 0, 0, 0, new nint(-3), 0, hInstance, 0);
    }

    private static nint WindowProc(nint hWnd, uint uMsg, nint wParam, nint lParam)
    {
        if (uMsg == WM_INPUT && _instance is not null)
        {
            _instance.HandleRawInput(lParam);
        }
        return DefWindowProcW(hWnd, uMsg, wParam, lParam);
    }

    private void HandleRawInput(nint hRawInput)
    {
        uint size = 0;
        GetRawInputData(hRawInput, RID_INPUT, 0, ref size, (uint)Marshal.SizeOf<RAWINPUTHEADER>());
        if (size == 0) return;

        nint buffer = Marshal.AllocHGlobal((nint)size);
        try
        {
            if (GetRawInputData(hRawInput, RID_INPUT, buffer, ref size, (uint)Marshal.SizeOf<RAWINPUTHEADER>()) != 0)
            {
                nint kbPtr = buffer + Marshal.SizeOf<RAWINPUTHEADER>();
                var kb = Marshal.PtrToStructure<RAWKEYBOARD>(kbPtr);

                if ((kb.Flags & 1) != 0) return;

                if (kb.VKey == _targetVKey && ModifiersMatch())
                {
                    Pressed?.Invoke();
                }
            }
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private bool ModifiersMatch()
    {
        bool ctrl = (GetAsyncKeyState(0x11) & 0x8000) != 0;
        bool alt = (GetAsyncKeyState(0x12) & 0x8000) != 0;
        bool shift = (GetAsyncKeyState(0x10) & 0x8000) != 0;
        bool win = (GetAsyncKeyState(0x5B) & 0x8000) != 0 || (GetAsyncKeyState(0x5C) & 0x8000) != 0;

        return ctrl == _ctrlRequired
            && alt == _altRequired
            && shift == _shiftRequired
            && win == _winRequired;
    }

    public void Dispose()
    {
        var rid = new RAWINPUTDEVICE
        {
            usUsagePage = 0x01,
            usUsage = 0x06,
            dwFlags = RIDEV_REMOVE,
            hwndTarget = 0
        };
        RegisterRawInputDevices(new[] { rid }, 1, (uint)Marshal.SizeOf<RAWINPUTDEVICE>());

        DestroyWindow(_hwnd);
        _instance = null;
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

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate nint WndProc(nint hWnd, uint uMsg, nint wParam, nint lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWINPUTDEVICE
    {
        public ushort usUsagePage;
        public ushort usUsage;
        public uint dwFlags;
        public nint hwndTarget;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWINPUTHEADER
    {
        public uint dwType;
        public uint dwSize;
        public nint hDevice;
        public nint wParam;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWKEYBOARD
    {
        public ushort MakeCode;
        public ushort Flags;
        public ushort Reserved;
        public ushort VKey;
        public uint Message;
        public uint ExtraInformation;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WNDCLASSEXW
    {
        public uint cbSize;
        public uint style;
        public nint lpfnWndProc;
        public int cbClsExtra;
        public int cbWndExtra;
        public nint hInstance;
        public nint hIcon;
        public nint hCursor;
        public nint hbrBackground;
        [MarshalAs(UnmanagedType.LPWStr)] public string? lpszMenuName;
        [MarshalAs(UnmanagedType.LPWStr)] public string lpszClassName;
        public nint hIconSm;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterRawInputDevices(RAWINPUTDEVICE[] pRawInputDevices, uint uiNumDevices, uint cbSize);

    [DllImport("user32.dll")]
    private static extern int GetRawInputData(nint hRawInput, uint uiCommand, nint pData, ref uint pcbSize, uint cbSizeHeader);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern ushort RegisterClassExW(ref WNDCLASSEXW lpwcx);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern nint CreateWindowExW(uint dwExStyle, string lpClassName, string? lpWindowName, uint dwStyle, int X, int Y, int nWidth, int nHeight, nint hWndParent, nint hMenu, nint hInstance, nint lpParam);

    [DllImport("user32.dll")]
    private static extern nint DefWindowProcW(nint hWnd, uint uMsg, nint wParam, nint lParam);

    [DllImport("user32.dll")]
    private static extern bool DestroyWindow(nint hWnd);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern nint GetModuleHandle(string? lpModuleName);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(uint vKey);
}
