namespace AlarmClock;

internal static class WindowsAlarmLaunch
{
  public static bool TryGetAlarmId(out Guid alarmId)
  {
    var args = Environment.GetCommandLineArgs();
    for (var index = 1; index < args.Length - 1; index++)
    {
      if (args[index] == "--alarm" && Guid.TryParse(args[index + 1], out alarmId))
        return true;
    }

    alarmId = Guid.Empty;
    return false;
  }
}
