using Microsoft.Maui.Devices;
using Microsoft.Maui.Storage;

namespace AlarmClock;

public partial class AlarmEditorPage : ContentPage
{
  private static readonly HashSet<string> SupportedAudioExtensions = new(StringComparer.OrdinalIgnoreCase)
  {
    ".mp3", ".wav", ".m4a", ".aac", ".ogg"
  };

  private static readonly FilePickerFileType AudioFileTypes = new(new Dictionary<DevicePlatform, IEnumerable<string>>
  {
    [DevicePlatform.Android] = ["audio/*"],
    [DevicePlatform.WinUI] = [".mp3", ".wav", ".m4a", ".aac", ".ogg"]
  });

  private static readonly DayOfWeek[] WeekDays =
  [
    DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
    DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
  ];

  private readonly HashSet<DayOfWeek> _selectedDays = [];
  private readonly TaskCompletionSource<Alarm?> _completion = new();
  private string? _selectedSoundFile;
  private string? _selectedSoundName;
  private bool _saved;

  public Task<Alarm?> Completion => _completion.Task;

  public AlarmEditorPage()
  {
    InitializeComponent();
    BuildDayButtons();
  }

  private void BuildDayButtons()
  {
    foreach (var day in WeekDays)
    {
      var button = new Button
      {
        Text = LocalizationManager.Instance.GetShortDayName(day).ToUpper(LocalizationManager.Instance.Culture),
        WidthRequest = 42,
        HeightRequest = 42,
        Padding = 0,
        CornerRadius = 14,
        FontSize = 12,
        BackgroundColor = Color.FromArgb("#202A42"),
        TextColor = Color.FromArgb("#9AA6C4"),
        AutomationId = day.ToString()
      };
      button.Clicked += (_, _) => ToggleDay(day, button);
      DaysLayout.Children.Add(button);
    }
  }

  private void ToggleDay(DayOfWeek day, Button button)
  {
    if (!_selectedDays.Add(day))
      _selectedDays.Remove(day);

    var selected = _selectedDays.Contains(day);
    button.BackgroundColor = Color.FromArgb(selected ? "#E0B96B" : "#202A42");
    button.TextColor = Color.FromArgb(selected ? "#151D33" : "#9AA6C4");
  }

  private async void OnChooseSoundClicked(object? sender, EventArgs e)
  {
    try
    {
      var selectedFile = await FilePicker.Default.PickAsync(new PickOptions
      {
        PickerTitle = LocalizationManager.Instance["ChooseMusic"],
        FileTypes = AudioFileTypes
      });
      if (selectedFile is null)
        return;

      var extension = GetSupportedExtension(selectedFile);
      if (extension is null)
      {
        await DisplayAlert(
          LocalizationManager.Instance["SoundSelectionFailed"],
          LocalizationManager.Instance["UnsupportedAudioFile"],
          LocalizationManager.Instance["Okay"]);
        return;
      }

      var directory = Alarm.GetSoundDirectory();
      Directory.CreateDirectory(directory);
      var newFileName = $"{Guid.NewGuid():N}{extension}";
      var destinationPath = Path.Combine(directory, newFileName);
      var copied = false;
      try
      {
        await using var source = await selectedFile.OpenReadAsync();
        await using var destination = File.Create(destinationPath);
        await source.CopyToAsync(destination);
        copied = true;
      }
      finally
      {
        if (!copied && File.Exists(destinationPath))
          File.Delete(destinationPath);
      }

      DeleteTemporarySoundFile();
      _selectedSoundFile = newFileName;
      _selectedSoundName = selectedFile.FileName;
      UpdateSoundSelection();
    }
    catch (Exception ex)
    {
      await DisplayAlert(
        LocalizationManager.Instance["SoundSelectionFailed"],
        ex.Message,
        LocalizationManager.Instance["Okay"]);
    }
  }

  private async void OnUseDefaultSoundClicked(object? sender, EventArgs e)
  {
    try
    {
      DeleteTemporarySoundFile();
      UpdateSoundSelection();
    }
    catch (Exception ex)
    {
      await DisplayAlert(
        LocalizationManager.Instance["SoundSelectionFailed"],
        ex.Message,
        LocalizationManager.Instance["Okay"]);
    }
  }

  private static string? GetSupportedExtension(FileResult file)
  {
    var extension = Path.GetExtension(file.FileName);
    if (SupportedAudioExtensions.Contains(extension))
      return extension.ToLowerInvariant();

    return file.ContentType?.ToLowerInvariant() switch
    {
      "audio/mpeg" => ".mp3",
      "audio/wav" or "audio/x-wav" or "audio/wave" or "audio/vnd.wave" => ".wav",
      "audio/mp4" or "audio/x-m4a" => ".m4a",
      "audio/aac" => ".aac",
      "audio/ogg" or "audio/vorbis" => ".ogg",
      _ => null
    };
  }

  private void UpdateSoundSelection() =>
    SoundSelectionLabel.Text = _selectedSoundName ?? LocalizationManager.Instance["DefaultAlarmSound"];

  private void DeleteTemporarySoundFile()
  {
    if (_saved || _selectedSoundFile is null)
      return;

    var path = Path.Combine(Alarm.GetSoundDirectory(), _selectedSoundFile);
    if (File.Exists(path))
      File.Delete(path);
    _selectedSoundFile = null;
    _selectedSoundName = null;
  }

  private async Task CancelEditorAsync()
  {
    try
    {
      DeleteTemporarySoundFile();
    }
    catch (Exception ex)
    {
      await DisplayAlert(
        LocalizationManager.Instance["SoundSelectionFailed"],
        ex.Message,
        LocalizationManager.Instance["Okay"]);
      return;
    }

    _completion.TrySetResult(null);
    await Navigation.PopModalAsync();
  }

  private async void OnSaveClicked(object? sender, EventArgs e)
  {
    var alarm = new Alarm
    {
      Time = AlarmTimePicker.Time,
      Label = string.IsNullOrWhiteSpace(AlarmLabelEntry.Text)
        ? LocalizationManager.Instance["DefaultAlarmLabel"]
        : AlarmLabelEntry.Text.Trim(),
      RepeatDays = _selectedDays.ToList(),
      SoundFile = _selectedSoundFile,
      SoundName = _selectedSoundName
    };

    _saved = true;
    _completion.TrySetResult(alarm);
    await Navigation.PopModalAsync();
  }

  private async void OnCancelClicked(object? sender, EventArgs e)
    => await CancelEditorAsync();

  protected override bool OnBackButtonPressed()
  {
    _ = CancelEditorAsync();
    return true;
  }
}
