using System.Runtime.InteropServices;

namespace WindowsWM;

public static class FocusMonitor
{
    private const uint EVENT_SYSTEM_MINIMIZESTART = 0x0016;
    private const uint WINEVENT_OUTOFCONTEXT = 0x0000;

    private static AppConfig? _config;
    private static nint _hook;
    private static WinEventDelegate? _delegate;

    public static void Start()
    {
        _delegate = new WinEventDelegate(OnWinEvent);
        _hook = SetWinEventHook(EVENT_SYSTEM_MINIMIZESTART, EVENT_SYSTEM_MINIMIZESTART, 0, _delegate, 0, 0, WINEVENT_OUTOFCONTEXT);
        if (_hook == 0)
        {
            Logger.Error("Failed to register SetWinEventHook for minimize monitoring.");
        }
    }

    public static void Stop()
    {
        if (_hook != 0)
        {
            UnhookWinEvent(_hook);
            _hook = 0;
        }
        _delegate = null;
    }

    public static void UpdateConfig(AppConfig config)
    {
        _config = config;
    }

    private static void OnWinEvent(nint hWinEventHook, uint eventType, nint hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
    {
        if (_config == null) return;
        if (idObject != 0 || idChild != 0) return;

        var targetHwnd = WindowFinder.Find(_config.TargetWindow);
        if (targetHwnd == 0) return;
        if (hwnd != targetHwnd) return;

        if (!WindowManager.IsHidden(hwnd))
        {
            WindowManager.HideWindow(hwnd);
        }
    }

    private delegate void WinEventDelegate(nint hWinEventHook, uint eventType, nint hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime);

    [DllImport("user32.dll")]
    private static extern nint SetWinEventHook(uint eventMin, uint eventMax, nint hmodWinEventProc, WinEventDelegate lpfnWinEventProc, uint idProcess, uint idThread, uint dwFlags);

    [DllImport("user32.dll")]
    private static extern bool UnhookWinEvent(nint hWinEventHook);
}
