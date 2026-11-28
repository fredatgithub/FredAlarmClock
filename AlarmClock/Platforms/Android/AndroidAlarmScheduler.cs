using System.Text.Json;
using Android.App;
using Android.Content;
using Android.Net;
using Android.OS;
using Android.Provider;
using Android;
using Microsoft.Maui.ApplicationModel;

namespace AlarmClock;

public sealed class AndroidAlarmScheduler : IAlarmScheduler
{
  private readonly Context _context = Android.App.Application.Context;

  public async Task ScheduleAsync(Alarm alarm)
  {
    if (OperatingSystem.IsAndroidVersionAtLeast(33) &&
        _context.CheckSelfPermission(Manifest.Permission.PostNotifications) != Android.Content.PM.Permission.Granted)
    {
      var permission = await Permissions.RequestAsync<Permissions.PostNotifications>();
      if (permission != PermissionStatus.Granted)
        throw new InvalidOperationException("Autorisez les notifications pour pouvoir arrêter facilement une alarme en cours.");
    }

    if (OperatingSystem.IsAndroidVersionAtLeast(31))
    {
      var alarmManager = (AlarmManager?)_context.GetSystemService(Context.AlarmService)
        ?? throw new InvalidOperationException("Le service d’alarmes Android est indisponible.");
      if (!alarmManager.CanScheduleExactAlarms())
      {
        var settingsIntent = new Intent(Settings.ActionRequestScheduleExactAlarm);
        settingsIntent.SetData(Android.Net.Uri.Parse($"package:{_context.PackageName}"));
        settingsIntent.AddFlags(ActivityFlags.NewTask);
        _context.StartActivity(settingsIntent);
        throw new InvalidOperationException("Autorisez les alarmes exactes dans les réglages Android, puis réactivez cette alarme.");
      }
    }

    Schedule(_context, alarm);
  }

  public Task CancelAsync(Guid alarmId)
  {
    var pendingIntent = CreatePendingIntent(_context, alarmId, null);
    var alarmManager = (AlarmManager?)_context.GetSystemService(Context.AlarmService)
      ?? throw new InvalidOperationException("Le service d’alarmes Android est indisponible.");
    alarmManager.Cancel(pendingIntent);
    pendingIntent.Cancel();
    return Task.CompletedTask;
  }

  internal static void Schedule(Context context, Alarm alarm)
  {
    var alarmManager = (AlarmManager?)context.GetSystemService(Context.AlarmService)
      ?? throw new InvalidOperationException("Le service d’alarmes Android est indisponible.");

    if (OperatingSystem.IsAndroidVersionAtLeast(31) && !alarmManager.CanScheduleExactAlarms())
      throw new InvalidOperationException("Autorisez les alarmes exactes dans les réglages Android pour programmer un réveil fiable.");

    var triggerAt = alarm.GetNextOccurrence(DateTimeOffset.Now).ToUnixTimeMilliseconds();
    var pendingIntent = CreatePendingIntent(context, alarm.Id, alarm);
    if (OperatingSystem.IsAndroidVersionAtLeast(23))
      alarmManager.SetExactAndAllowWhileIdle(AlarmType.RtcWakeup, triggerAt, pendingIntent);
    else
      alarmManager.SetExact(AlarmType.RtcWakeup, triggerAt, pendingIntent);
  }

  private static PendingIntent CreatePendingIntent(Context context, Guid alarmId, Alarm? alarm)
  {
    var intent = new Intent(context, typeof(AlarmReceiver));
    if (alarm is not null)
      intent.PutExtra(AlarmReceiver.AlarmDataExtra, JsonSerializer.Serialize(alarm));

    var requestCode = BitConverter.ToInt32(alarmId.ToByteArray(), 0);
    var flags = PendingIntentFlags.UpdateCurrent;
    if (OperatingSystem.IsAndroidVersionAtLeast(23))
      flags |= PendingIntentFlags.Immutable;

    return PendingIntent.GetBroadcast(
      context,
      requestCode,
      intent,
      flags)
      ?? throw new InvalidOperationException("Impossible de créer le déclencheur d’alarme Android.");
  }
}
