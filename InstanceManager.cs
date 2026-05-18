using System.Diagnostics;

namespace WindowsWM;

public static class InstanceManager
{
    private const string MutexName = "WindowsWM_SingleInstance_Mutex";
    private static Mutex? _mutex;

    public static bool TryAcquireMutex()
    {
        bool createdNew;
        _mutex = new Mutex(true, MutexName, out createdNew);
        return createdNew;
    }

    public static bool IsAlreadyRunning()
    {
        try
        {
            using var mutex = Mutex.OpenExisting(MutexName);
            return true;
        }
        catch (WaitHandleCannotBeOpenedException)
        {
            return false;
        }
    }

    public static void Start()
    {
        if (IsAlreadyRunning()) return;

        string exePath = Process.GetCurrentProcess().MainModule?.FileName
            ?? Path.Combine(AppContext.BaseDirectory, "Windows WM.exe");

        Process.Start(new ProcessStartInfo(exePath)
        {
            UseShellExecute = true,
            WorkingDirectory = AppContext.BaseDirectory
        });
    }

    public static void Stop()
    {
        string currentName = Process.GetCurrentProcess().ProcessName;
        int currentId = Process.GetCurrentProcess().Id;

        foreach (var p in Process.GetProcessesByName(currentName))
        {
            if (p.Id != currentId)
            {
                try
                {
                    p.Kill();
                    p.WaitForExit(5000);
                }
                catch { }
            }
        }
    }

    public static void Restart()
    {
        Stop();
        Start();
    }
}
