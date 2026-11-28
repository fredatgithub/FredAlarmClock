using Android.App;
using Android.Content;
using Android.Media;
using Android.OS;
using AndroidX.Core.App;

namespace AlarmClock;

[Service(Exported = false, ForegroundServiceType = (Android.Content.PM.ForegroundService)2)]
public sealed class AlarmRingService : Service
{
  internal const string LabelExtra = "alarm_label";
  private const string ChannelId = "alarm_ringing";
  private const int NotificationId = 7312;
  private MediaPlayer? _player;
  private PowerManager.WakeLock? _wakeLock;

  public override IBinder? OnBind(Intent? intent) => null;

  public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
  {
    if (intent?.Action == "stop_alarm")
    {
      StopRinging();
      StopSelf();
      return StartCommandResult.NotSticky;
    }

    EnsureNotificationChannel();
    var label = intent?.GetStringExtra(LabelExtra) ?? "Réveil";
    var notification = BuildNotification(label);
    if (OperatingSystem.IsAndroidVersionAtLeast(29))
      StartForeground(NotificationId, notification, Android.Content.PM.ForegroundService.TypeMediaPlayback);
    else
      StartForeground(NotificationId, notification);

    _wakeLock ??= ((PowerManager?)GetSystemService(PowerService))?
      .NewWakeLock(WakeLockFlags.Partial, "AlarmClock:AlarmRinging");
    if (_wakeLock?.IsHeld == false)
      _wakeLock.Acquire(2 * 60 * 60 * 1000L);

    StartRinging();
    return StartCommandResult.Sticky;
  }

  public override void OnDestroy()
  {
    StopRinging();
    base.OnDestroy();
  }

  private Notification BuildNotification(string label)
  {
    var stopIntent = new Intent(this, typeof(AlarmRingService));
    stopIntent.SetAction("stop_alarm");
    var stopPendingIntent = PendingIntent.GetService(
      this,
      1,
      stopIntent,
      PendingIntentFlags.UpdateCurrent |
      (OperatingSystem.IsAndroidVersionAtLeast(23) ? PendingIntentFlags.Immutable : 0))
      ?? throw new InvalidOperationException("Impossible de préparer le bouton d’arrêt de l’alarme.");

    var builder = new NotificationCompat.Builder(this, ChannelId);
    builder.SetSmallIcon(ApplicationInfo!.Icon);
    builder.SetContentTitle("Votre réveil sonne");
    builder.SetContentText(label);
    builder.SetCategory(NotificationCompat.CategoryAlarm);
    builder.SetPriority(NotificationCompat.PriorityMax);
    builder.SetOngoing(true);
    builder.AddAction(0, "Arrêter", stopPendingIntent);
    return builder.Build()
      ?? throw new InvalidOperationException("Impossible de créer la notification de l’alarme.");
  }

  private void EnsureNotificationChannel()
  {
    if (!OperatingSystem.IsAndroidVersionAtLeast(26))
      return;

    var manager = (NotificationManager?)GetSystemService(NotificationService)
      ?? throw new InvalidOperationException("Le service de notifications Android est indisponible.");
    manager.CreateNotificationChannel(new NotificationChannel(
      ChannelId,
      "Alarmes en cours",
      NotificationImportance.High)
    {
      Description = "Notification affichée pendant la sonnerie d’une alarme."
    });
  }

  private void StopRinging()
  {
    if (_player is not null)
    {
      if (_player.IsPlaying)
        _player.Stop();
      _player.Release();
      _player.Dispose();
      _player = null;
    }
    if (_wakeLock?.IsHeld == true)
      _wakeLock.Release();
    _wakeLock?.Dispose();
    _wakeLock = null;
    if (OperatingSystem.IsAndroidVersionAtLeast(24))
      StopForeground(StopForegroundFlags.Remove);
    else
      StopForeground(true);
  }

  private void StartRinging()
  {
    if (_player?.IsPlaying == true)
      return;

    var alarmUri = RingtoneManager.GetDefaultUri(RingtoneType.Alarm)
      ?? RingtoneManager.GetDefaultUri(RingtoneType.Notification)
      ?? throw new InvalidOperationException("Aucune sonnerie n’est disponible sur cet appareil.");
    var player = new MediaPlayer();
    try
    {
      var attributesBuilder = new AudioAttributes.Builder();
      attributesBuilder.SetUsage(AudioUsageKind.Alarm);
      attributesBuilder.SetContentType(AudioContentType.Sonification);
      var audioAttributes = attributesBuilder.Build()
        ?? throw new InvalidOperationException("Impossible de configurer la sonnerie de l’alarme.");
      player.SetAudioAttributes(audioAttributes);
      player.SetDataSource(this, alarmUri);
      player.Looping = true;
      player.Prepare();
      player.Start();
      _player = player;
    }
    catch
    {
      player.Release();
      player.Dispose();
      throw;
    }
  }
}
