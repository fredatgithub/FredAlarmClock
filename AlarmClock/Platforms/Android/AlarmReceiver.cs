using System.Text.Json;
using Android.App;
using Android.Content;
using Android.OS;
using Android.Util;

namespace AlarmClock;

[BroadcastReceiver(Enabled = true, Exported = false)]
public sealed class AlarmReceiver : BroadcastReceiver
{
  internal const string AlarmDataExtra = "alarm_data";
  private const string LogTag = "AlarmClock";

  public override void OnReceive(Context? context, Intent? intent)
  {
    if (context is null || intent is null)
      return;

    var data = intent.GetStringExtra(AlarmDataExtra);
    if (string.IsNullOrWhiteSpace(data))
    {
      Log.Error(LogTag, "An alarm broadcast was received without alarm data.");
      return;
    }

    try
    {
      var alarm = JsonSerializer.Deserialize<Alarm>(data)
        ?? throw new InvalidDataException("Alarm data could not be decoded.");

      if (alarm.RepeatDays.Count > 0)
        AndroidAlarmScheduler.Schedule(context, alarm);
      else
        DisableOneShotAlarm(alarm.Id);

      var serviceIntent = new Intent(context, typeof(AlarmRingService));
      serviceIntent.PutExtra(AlarmRingService.LabelExtra, alarm.Label);
      serviceIntent.PutExtra(AlarmRingService.SoundFileExtra, alarm.SoundFile);
      if (OperatingSystem.IsAndroidVersionAtLeast(26))
        context.StartForegroundService(serviceIntent);
      else
        context.StartService(serviceIntent);
    }
    catch (Exception ex)
    {
      Log.Error(LogTag, $"Could not process an alarm broadcast: {ex}");
    }
  }

  internal static void RestoreAlarms(Context context)
  {
    try
    {
      var json = Preferences.Default.Get("saved_alarms", string.Empty);
      List<Alarm> alarms = string.IsNullOrWhiteSpace(json)
        ? []
        : JsonSerializer.Deserialize<List<Alarm>>(json) ?? [];
      foreach (var alarm in alarms.Where(item => item.IsEnabled))
        AndroidAlarmScheduler.Schedule(context, alarm);
    }
    catch (Exception ex)
    {
      Log.Error(LogTag, $"Could not restore alarms after device startup: {ex}");
    }
  }

  private static void DisableOneShotAlarm(Guid alarmId)
  {
    var alarms = JsonSerializer.Deserialize<List<Alarm>>(
      Preferences.Default.Get("saved_alarms", string.Empty)) ?? [];
    var alarm = alarms.FirstOrDefault(item => item.Id == alarmId);
    if (alarm is null)
      return;

    alarm.IsEnabled = false;
    Preferences.Default.Set("saved_alarms", JsonSerializer.Serialize(alarms));
  }
}
