using System.Text.Json;
using System.Text.Json.Serialization;

namespace WindowsWM;

public record HotkeyConfig
{
    [JsonPropertyName("key")]
    public string Key { get; init; } = "F12";

    [JsonPropertyName("modifiers")]
    public List<string> Modifiers { get; init; } = new() { "Ctrl", "Alt" };
}

public record TargetWindowConfig
{
    [JsonPropertyName("matchBy")]
    public string MatchBy { get; init; } = "processName";

    [JsonPropertyName("value")]
    public string Value { get; init; } = "";
}

public record AppConfig
{
    [JsonPropertyName("hotkey")]
    public HotkeyConfig Hotkey { get; init; } = new();

    [JsonPropertyName("targetWindow")]
    public TargetWindowConfig TargetWindow { get; init; } = new();

    [JsonPropertyName("autoHideOnFocusLost")]
    public bool AutoHideOnFocusLost { get; init; } = false;

    [JsonPropertyName("autoCloseAfterMinutes")]
    public double AutoCloseAfterMinutes { get; init; } = 0;

    public static AppConfig Load()
    {
        string configDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "WindowsWM");
        string configPath = Path.Combine(configDir, "config.json");
        if (!File.Exists(configPath))
        {
            // Migrate from old location (next to executable)
            string oldPath = Path.Combine(AppContext.BaseDirectory, "config.json");
            if (File.Exists(oldPath))
            {
                Directory.CreateDirectory(configDir);
                File.Copy(oldPath, configPath);
                File.Delete(oldPath);
            }
            else
            {
                return new AppConfig();
            }
        }

        try
        {
            string json = File.ReadAllText(configPath);
            return JsonSerializer.Deserialize<AppConfig>(json) ?? new AppConfig();
        }
        catch
        {
            return new AppConfig();
        }
    }
}
