using System.Diagnostics;
using System.Runtime.InteropServices;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Storage;

namespace AlarmClock;

internal static class WindowsAlarmSound
{
  private const uint SoundAlias = 0x00010000;
  private const uint SoundAsync = 0x00000001;
  private const uint SoundLoop = 0x00000008;
  private static MediaPlayer? _mediaPlayer;

  [DllImport("winmm.dll", CharSet = CharSet.Unicode, SetLastError = true)]
  private static extern bool PlaySound(string? sound, IntPtr module, uint flags);

  public static async Task<bool> StartAsync(string? soundFilePath)
  {
    Stop();
    if (string.IsNullOrWhiteSpace(soundFilePath))
    {
      StartSystemSound();
      return true;
    }

    try
    {
      var file = await StorageFile.GetFileFromPathAsync(soundFilePath);
      var player = new MediaPlayer
      {
        IsLoopingEnabled = true,
        Source = MediaSource.CreateFromStorageFile(file)
      };
      player.Play();
      _mediaPlayer = player;
      return true;
    }
    catch (Exception ex)
    {
      Debug.WriteLine($"Could not play the selected alarm sound: {ex}");
      StartSystemSound();
      return false;
    }
  }

  public static void Stop()
  {
    _mediaPlayer?.Pause();
    _mediaPlayer?.Dispose();
    _mediaPlayer = null;
    PlaySound(null, IntPtr.Zero, 0);
  }

  private static void StartSystemSound()
  {
    if (!PlaySound("SystemExclamation", IntPtr.Zero, SoundAlias | SoundAsync | SoundLoop))
      throw new InvalidOperationException(LocalizationManager.Instance["WindowsSoundFailed"]);
  }
}
