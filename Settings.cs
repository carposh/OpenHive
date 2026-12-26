using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sparedesk;

public class Settings
{
    public List<string> Programs { get; set; } = [];
    public bool ScheduleOn { get; set; }
    public string From { get; set; } = "22:00";
    public string To { get; set; } = "07:00";
    public bool[] Days { get; set; } = [true, true, true, true, true, true, true];
    public bool OnlyWhenAway { get; set; } = true;
    public int StartKey { get; set; }
    public int StartKeyDelay { get; set; } = 30;

    const int F1 = 0x70;

    [JsonIgnore]
    public int ScheduledKey => StartKey == 0 ? F1 : StartKey;

    static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Sparedesk", "settings.json");

    public static Settings Load()
    {
        try
        {
            var loaded = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath));
            if (loaded is { Programs: not null, Days.Length: 7 } && IsTime(loaded.From) && IsTime(loaded.To)) return loaded;
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { }
        return new Settings();
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        var fresh = FilePath + ".new";
        File.WriteAllText(fresh, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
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
