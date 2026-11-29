using System.ComponentModel;
using System.Text.Json.Serialization;
using Microsoft.Maui.Storage;

namespace AlarmClock;

public sealed class Alarm : INotifyPropertyChanged
{
  public Guid Id { get; set; } = Guid.NewGuid();
  public TimeSpan Time { get; set; } = new(7, 0, 0);
  public string Label { get; set; } = "Réveil";
  public bool IsEnabled { get; set; } = true;
  public List<DayOfWeek> RepeatDays { get; set; } = [];
  public string? SoundFile { get; set; }
  public string? SoundName { get; set; }

  [JsonIgnore]
  public string Summary => RepeatDays.Count == 0
    ? LocalizationManager.Instance["OneTime"]
    : string.Join(" · ", RepeatDays.OrderBy(day => ((int)day + 6) % 7).Select(ShortDayName));

  public event PropertyChangedEventHandler? PropertyChanged;

  public void RefreshLocalizedText() =>
    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Summary)));

  public string? ResolveSoundPath()
  {
    if (string.IsNullOrWhiteSpace(SoundFile))
      return null;
    if (Path.GetFileName(SoundFile) != SoundFile ||
        SoundFile.Contains('/') ||
        SoundFile.Contains('\\'))
      throw new InvalidDataException(LocalizationManager.Instance["InvalidSoundPath"]);

    return Path.Combine(GetSoundDirectory(), SoundFile);
  }

  public static string GetSoundDirectory() =>
    Path.Combine(FileSystem.AppDataDirectory, "alarm-audio");

  public DateTimeOffset GetNextOccurrence(DateTimeOffset now)
  {
    var localNow = now.ToLocalTime();
    for (var daysAhead = 0; daysAhead <= 7; daysAhead++)
    {
      var date = localNow.Date.AddDays(daysAhead);
      if (RepeatDays.Count > 0 && !RepeatDays.Contains(date.DayOfWeek))
        continue;

      var localCandidate = date.Add(Time);
      var candidate = new DateTimeOffset(localCandidate, TimeZoneInfo.Local.GetUtcOffset(localCandidate));
      if (candidate > localNow)
        return candidate;
    }

    throw new InvalidOperationException(LocalizationManager.Instance["NextOccurrenceError"]);
  }

  public static string ShortDayName(DayOfWeek day) => LocalizationManager.Instance.GetShortDayName(day);
}
