namespace AlarmClock;

public partial class AlarmEditorPage : ContentPage
{
  private static readonly DayOfWeek[] WeekDays =
  [
    DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
    DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
  ];

  private readonly HashSet<DayOfWeek> _selectedDays = [];
  private readonly TaskCompletionSource<Alarm?> _completion = new();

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

  private async void OnSaveClicked(object? sender, EventArgs e)
  {
    var alarm = new Alarm
    {
      Time = AlarmTimePicker.Time,
      Label = string.IsNullOrWhiteSpace(AlarmLabelEntry.Text)
        ? LocalizationManager.Instance["DefaultAlarmLabel"]
        : AlarmLabelEntry.Text.Trim(),
      RepeatDays = _selectedDays.ToList()
    };

    _completion.TrySetResult(alarm);
    await Navigation.PopModalAsync();
  }

  private async void OnCancelClicked(object? sender, EventArgs e)
  {
    _completion.TrySetResult(null);
    await Navigation.PopModalAsync();
  }

  protected override bool OnBackButtonPressed()
  {
    _completion.TrySetResult(null);
    return base.OnBackButtonPressed();
  }
}
