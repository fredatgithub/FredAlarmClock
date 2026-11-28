namespace AlarmClock;

public sealed class Alarm
{
  public Guid Id { get; set; } = Guid.NewGuid();
  public TimeSpan Time { get; set; } = new(7, 0, 0);
  public string Label { get; set; } = "Réveil";
  public bool IsEnabled { get; set; } = true;
  public List<DayOfWeek> RepeatDays { get; set; } = [];

  public string Summary => RepeatDays.Count == 0
    ? "Une seule fois"
    : string.Join(" · ", RepeatDays.OrderBy(day => ((int)day + 6) % 7).Select(ShortDayName));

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

    throw new InvalidOperationException("Impossible de calculer la prochaine occurrence de l’alarme.");
  }

  public static string ShortDayName(DayOfWeek day) => day switch
  {
    DayOfWeek.Monday => "Lun",
    DayOfWeek.Tuesday => "Mar",
    DayOfWeek.Wednesday => "Mer",
    DayOfWeek.Thursday => "Jeu",
    DayOfWeek.Friday => "Ven",
    DayOfWeek.Saturday => "Sam",
    DayOfWeek.Sunday => "Dim",
    _ => throw new ArgumentOutOfRangeException(nameof(day))
  };
}
