using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace OpenHive;

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(Settings))]
partial class Json : JsonSerializerContext;

[JsonSerializable(typeof(Order))]
partial class OrderJson : JsonSerializerContext;

public class Settings
{
    public List<string> Programs { get; set; } = [];
    public List<string> SwitchedOff { get; set; } = [];
    public bool ScheduleOn { get; set; }
    public string From { get; set; } = "22:00";
    public string To { get; set; } = "07:00";
    public bool[] Days { get; set; } = [true, true, true, true, true, true, true];
    public bool OnlyWhenAway { get; set; } = true;
    public bool Sound { get; set; }
    [JsonPropertyName("MacroKey")]
    public int StartKey { get; set; } = F1;
    [JsonPropertyName("StartKey"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int EarlierStartKey { get; set; }
    public int StartKeyDelay { get; set; } = 30;

    [JsonIgnore]
    public IEnumerable<string> SwitchedOn => Programs.Where(p => !SwitchedOff.Contains(p));

    const int F1 = 0x70;

    static readonly string FilePath = PathFor("OpenHive");
    static readonly string EarlierNamePath = PathFor("Sparedesk");

    static string PathFor(string app) => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), app, "settings.json");

    public static Settings Load() => Load(FilePath, EarlierNamePath);

    public static Settings Load(params string[] paths)
    {
        foreach (var path in paths.Where(File.Exists))
        {
            try
            {
                var loaded = JsonSerializer.Deserialize(File.ReadAllText(path), Json.Default.Settings);
                if (loaded is { Programs: not null, SwitchedOff: not null, Days.Length: 7 } && IsTime(loaded.From) && IsTime(loaded.To))
                {
                    if (loaded.EarlierStartKey != 0) (loaded.StartKey, loaded.EarlierStartKey) = (loaded.EarlierStartKey, 0);
                    return loaded;
                }
            }
            catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { }
        }
        return new Settings();
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        var fresh = FilePath + ".new";
        File.WriteAllText(fresh, JsonSerializer.Serialize(this, Json.Default.Settings));
        File.Move(fresh, FilePath, true);
    }

    static bool TryTime(string? text, out TimeOnly time) =>
        TimeOnly.TryParseExact(text, ["H:mm", "HH:mm"], CultureInfo.InvariantCulture, DateTimeStyles.None, out time);

    public static bool IsTime(string? text) => TryTime(text, out _);

    public bool IsActive(DateTime now)
    {
        if (!ScheduleOn || !TryTime(From, out var from) || !TryTime(To, out var to)) return false;
        var time = TimeOnly.FromDateTime(now);
        var today = Days[(int)now.DayOfWeek];
        if (from < to) return today && time >= from && time < to;
        return today && time >= from || Days[(int)now.AddDays(-1).DayOfWeek] && time < to;
    }
}
