using Android.App;
using Android.Content;
using Android.Media;
using Android.OS;
using Android.Util;
using AndroidX.Core.App;

namespace AlarmClock;

[Service(Exported = false, ForegroundServiceType = (Android.Content.PM.ForegroundService)2)]
public sealed class AlarmRingService : Service
{
  internal const string LabelExtra = "alarm_label";
  internal const string SoundFileExtra = "alarm_sound_file";
  private const string ChannelId = "alarm_ringing";
  private const int NotificationId = 7312;
  private const string LogTag = "AlarmClock";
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
    var label = intent?.GetStringExtra(LabelExtra) ?? LocalizationManager.Instance["DefaultAlarmLabel"];
    var notification = BuildNotification(label);
    if (OperatingSystem.IsAndroidVersionAtLeast(29))
      StartForeground(NotificationId, notification, Android.Content.PM.ForegroundService.TypeMediaPlayback);
    else
      StartForeground(NotificationId, notification);

    _wakeLock ??= ((PowerManager?)GetSystemService(PowerService))?
      .NewWakeLock(WakeLockFlags.Partial, "AlarmClock:AlarmRinging");
    if (_wakeLock?.IsHeld == false)
      _wakeLock.Acquire(2 * 60 * 60 * 1000L);

    var soundFile = intent?.GetStringExtra(SoundFileExtra);
    try
    {
      StartRinging(soundFile);
    }
    catch (Exception ex) when (!string.IsNullOrWhiteSpace(soundFile))
    {
      Log.Error(LogTag, $"Could not play the selected alarm audio: {ex}");
      StartRinging(null);
      var manager = (NotificationManager?)GetSystemService(NotificationService)
        ?? throw new InvalidOperationException(LocalizationManager.Instance["AndroidNotificationServiceUnavailable"]);
      manager.Notify(NotificationId, BuildNotification(label, soundFallback: true));
    }

    return StartCommandResult.Sticky;
  }

  public override void OnDestroy()
  {
    StopRinging();
    base.OnDestroy();
  }

  private Notification BuildNotification(string label, bool soundFallback = false)
  {
    var stopIntent = new Intent(this, typeof(AlarmRingService));
    stopIntent.SetAction("stop_alarm");
    var stopPendingIntent = PendingIntent.GetService(
      this,
      1,
      stopIntent,
      PendingIntentFlags.UpdateCurrent |
      (OperatingSystem.IsAndroidVersionAtLeast(23) ? PendingIntentFlags.Immutable : 0))
      ?? throw new InvalidOperationException(LocalizationManager.Instance["AlarmActionUnavailable"]);

    var builder = new NotificationCompat.Builder(this, ChannelId);
    builder.SetSmallIcon(ApplicationInfo!.Icon);
    builder.SetContentTitle(LocalizationManager.Instance["RingingTitle"]);
    builder.SetContentText(soundFallback ? LocalizationManager.Instance["CustomSoundFallback"] : label);
    builder.SetCategory(NotificationCompat.CategoryAlarm);
    builder.SetPriority(NotificationCompat.PriorityMax);
    builder.SetOngoing(true);
    builder.AddAction(0, LocalizationManager.Instance["Stop"], stopPendingIntent);
    return builder.Build()
      ?? throw new InvalidOperationException(LocalizationManager.Instance["AlarmNotificationUnavailable"]);
  }

  private void EnsureNotificationChannel()
  {
    if (!OperatingSystem.IsAndroidVersionAtLeast(26))
      return;

    var manager = (NotificationManager?)GetSystemService(NotificationService)
      ?? throw new InvalidOperationException(LocalizationManager.Instance["AndroidNotificationServiceUnavailable"]);
    manager.CreateNotificationChannel(new NotificationChannel(
      ChannelId,
      LocalizationManager.Instance["AlarmNotificationChannel"],
      NotificationImportance.High)
    {
      Description = LocalizationManager.Instance["AlarmNotificationDescription"]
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

  private void StartRinging(string? soundFile)
  {
    if (_player?.IsPlaying == true)
      return;

    var player = new MediaPlayer();
    try
    {
      var attributesBuilder = new AudioAttributes.Builder();
      attributesBuilder.SetUsage(AudioUsageKind.Alarm);
      attributesBuilder.SetContentType(AudioContentType.Sonification);
      var audioAttributes = attributesBuilder.Build()
        ?? throw new InvalidOperationException(LocalizationManager.Instance["AudioConfigurationFailed"]);
      player.SetAudioAttributes(audioAttributes);
      if (string.IsNullOrWhiteSpace(soundFile))
      {
        var alarmUri = RingtoneManager.GetDefaultUri(RingtoneType.Alarm)
          ?? RingtoneManager.GetDefaultUri(RingtoneType.Notification)
          ?? throw new InvalidOperationException(LocalizationManager.Instance["NoAlarmToneAvailable"]);
        player.SetDataSource(this, alarmUri);
      }
      else
      {
        var path = new Alarm { SoundFile = soundFile }.ResolveSoundPath()
          ?? throw new InvalidDataException(LocalizationManager.Instance["InvalidSoundPath"]);
        if (!File.Exists(path))
          throw new FileNotFoundException(LocalizationManager.Instance["NoAlarmToneAvailable"], path);
        player.SetDataSource(path);
      }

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
