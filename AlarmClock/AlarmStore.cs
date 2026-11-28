using System.Text.Json;

namespace AlarmClock;

public sealed class AlarmStore
{
  private const string StorageKey = "saved_alarms";
  private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.General);

  public List<Alarm> Load()
  {
    var json = Preferences.Default.Get(StorageKey, string.Empty);
    return string.IsNullOrWhiteSpace(json)
      ? []
      : JsonSerializer.Deserialize<List<Alarm>>(json, JsonOptions)
        ?? throw new InvalidDataException(LocalizationManager.Instance["StoredAlarmsCorrupt"]);
  }

  public void Save(IEnumerable<Alarm> alarms)
  {
    Preferences.Default.Set(StorageKey, JsonSerializer.Serialize(alarms, JsonOptions));
  }
}
