using System.Runtime.InteropServices;

namespace WindowsWM;

public static class FocusMonitor
{
    private const uint EVENT_SYSTEM_MINIMIZESTART = 0x0016;
    private const uint EVENT_OBJECT_LOCATIONCHANGE = 0x800B;
    private const uint WINEVENT_OUTOFCONTEXT = 0x0000;

    private static AppConfig? _config;
    private static nint _minimizeHook;
    private static WinEventDelegate? _minimizeDelegate;
    private static nint _locationHook;
    private static WinEventDelegate? _locationDelegate;

    private static System.Windows.Forms.Timer? _pollTimer;
    private static bool _lastFullscreen;

    public static void Start()
    {
        _minimizeDelegate = new WinEventDelegate(OnMinimizeEvent);
        _minimizeHook = SetWinEventHook(EVENT_SYSTEM_MINIMIZESTART, EVENT_SYSTEM_MINIMIZESTART, 0, _minimizeDelegate, 0, 0, WINEVENT_OUTOFCONTEXT);
        if (_minimizeHook == 0)
        {
            Logger.Error("Failed to register SetWinEventHook for minimize monitoring.");
        }

        _locationDelegate = new WinEventDelegate(OnLocationChangeEvent);
        _locationHook = SetWinEventHook(EVENT_OBJECT_LOCATIONCHANGE, EVENT_OBJECT_LOCATIONCHANGE, 0, _locationDelegate, 0, 0, WINEVENT_OUTOFCONTEXT);
        if (_locationHook == 0)
        {
            Logger.Error("Failed to register SetWinEventHook for location monitoring.");
        }

        _pollTimer = new System.Windows.Forms.Timer { Interval = 500 };
        _pollTimer.Tick += OnPollTick;
        _pollTimer.Start();

        Logger.Info("FocusMonitor started.");
    }

    public static void Stop()
    {
        if (_minimizeHook != 0)
        {
            UnhookWinEvent(_minimizeHook);
            _minimizeHook = 0;
        }
        _minimizeDelegate = null;

        if (_locationHook != 0)
        {
            UnhookWinEvent(_locationHook);
            _locationHook = 0;
        }
        _locationDelegate = null;

        _pollTimer?.Stop();
        _pollTimer?.Dispose();
        _pollTimer = null;
    }

    public static void UpdateConfig(AppConfig config)
    {
        _config = config;
    }

    private static void OnMinimizeEvent(nint hWinEventHook, uint eventType, nint hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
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

    private static void OnLocationChangeEvent(nint hWinEventHook, uint eventType, nint hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
    {
        if (_config == null) return;
        if (idObject != 0 || idChild != 0) return;

        var targetHwnd = WindowFinder.Find(_config.TargetWindow);
        if (targetHwnd == 0) return;
        if (hwnd != targetHwnd) return;

        DetectFullscreenTransition(targetHwnd);
    }

    private static void OnPollTick(object? sender, EventArgs e)
    {
        if (_config == null) return;
        var targetHwnd = WindowFinder.Find(_config.TargetWindow);
        if (targetHwnd == 0) return;

        DetectFullscreenTransition(targetHwnd);
    }

    private static void DetectFullscreenTransition(nint hwnd)
    {
        var (byGeometry, _, _, _) = FullscreenDetector.GetFullscreenStates(hwnd);

        if (byGeometry != _lastFullscreen)
        {
            _lastFullscreen = byGeometry;
            if (byGeometry)
            {
                Logger.Info("[全屏] 进入全屏");
            }
            else
            {
                Logger.Info("[全屏] 退出全屏");
                if (!WindowManager.IsHidden(hwnd))
                {
                    WindowManager.HideWindow(hwnd);
                }
            }
        }
    }

    private delegate void WinEventDelegate(nint hWinEventHook, uint eventType, nint hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime);

    [DllImport("user32.dll")]
    private static extern nint SetWinEventHook(uint eventMin, uint eventMax, nint hmodWinEventProc, WinEventDelegate lpfnWinEventProc, uint idProcess, uint idThread, uint dwFlags);

    [DllImport("user32.dll")]
    private static extern bool UnhookWinEvent(nint hWinEventHook);
}
