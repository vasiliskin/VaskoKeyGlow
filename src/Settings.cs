using System.Text.Json;
using System.Text.Json.Serialization;

namespace VaskoKeyGlow;

public sealed class Settings
{
    public int OpacityPercent { get; set; } = 70;      // 10..100
    public string Scale { get; set; } = "M";           // S / M / L
    public bool FadeEnabled { get; set; } = true;
    public int FadeSeconds { get; set; } = 5;
    public bool IsoLayout { get; set; }
    public string EnterStyle { get; set; } = "ansi";   // ansi / iso / big
    public bool AutoStart { get; set; }
    // int.MinValue = «позиция не задана» (отрицательные координаты валидны: монитор левее/выше основного)
    public int PosX { get; set; } = int.MinValue;
    public int PosY { get; set; } = int.MinValue;

    [JsonIgnore]
    public static string FilePath =>
        Path.Combine(AppContext.BaseDirectory, "vaskokeyglow.settings.json");

    [JsonIgnore]
    public int KeyUnit => Scale switch { "S" => 30, "L" => 48, _ => 38 };

    [JsonIgnore]
    public EnterStyle Enter => EnterStyle switch
    {
        "iso" => VaskoKeyGlow.EnterStyle.Iso,
        "big" => VaskoKeyGlow.EnterStyle.Big,
        _ => VaskoKeyGlow.EnterStyle.Ansi,
    };

    public static Settings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new();
        }
        catch { /* повреждённый файл — берём дефолт */ }
        return new();
    }

    public void Save()
    {
        try
        {
            File.WriteAllText(FilePath,
                JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { /* нет прав на запись рядом с exe — молча пропускаем */ }
    }
}
