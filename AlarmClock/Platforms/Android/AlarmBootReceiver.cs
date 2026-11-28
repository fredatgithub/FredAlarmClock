using Android.App;
using Android.Content;

namespace AlarmClock;

[BroadcastReceiver(Enabled = true, Exported = true)]
[IntentFilter(new[] { Intent.ActionBootCompleted })]
public sealed class AlarmBootReceiver : BroadcastReceiver
{
  public override void OnReceive(Context? context, Intent? intent)
  {
    if (context is not null && intent?.Action == Intent.ActionBootCompleted)
      AlarmReceiver.RestoreAlarms(context);
  }
}
