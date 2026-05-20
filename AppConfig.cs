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

    [JsonPropertyName("autoCloseAfterMinutes")]
    public double AutoCloseAfterMinutes { get; init; } = 0;

    [JsonPropertyName("autoStartOnBoot")]
    public bool AutoStartOnBoot { get; init; } = false;

    [JsonPropertyName("autoFullscreenOnShow")]
    public bool AutoFullscreenOnShow { get; init; } = true;

    [JsonPropertyName("autoHideOnFullscreenExit")]
    public bool AutoHideOnFullscreenExit { get; init; } = true;

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(TargetWindow.Value))
            throw new InvalidOperationException("Configuration error: targetWindow.value cannot be empty.");
        if (AutoCloseAfterMinutes < 0)
            throw new InvalidOperationException("Configuration error: autoCloseAfterMinutes cannot be negative.");
    }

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
