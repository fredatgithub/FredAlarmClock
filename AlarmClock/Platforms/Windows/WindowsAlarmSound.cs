using System.Runtime.InteropServices;

namespace AlarmClock;

internal static class WindowsAlarmSound
{
  private const uint SoundAlias = 0x00010000;
  private const uint SoundAsync = 0x00000001;
  private const uint SoundLoop = 0x00000008;

  [DllImport("winmm.dll", CharSet = CharSet.Unicode, SetLastError = true)]
  private static extern bool PlaySound(string? sound, IntPtr module, uint flags);

  public static void Start()
  {
    if (!PlaySound("SystemExclamation", IntPtr.Zero, SoundAlias | SoundAsync | SoundLoop))
      throw new InvalidOperationException(LocalizationManager.Instance["WindowsSoundFailed"]);
  }

  public static void Stop() => PlaySound(null, IntPtr.Zero, 0);
}
