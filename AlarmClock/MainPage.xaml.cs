using System.Collections.ObjectModel;
namespace AlarmClock;

public partial class MainPage : ContentPage
{
  private readonly AlarmStore _store;
  private readonly IAlarmScheduler _scheduler;
  private readonly ObservableCollection<Alarm> _alarms = [];
  private IDispatcherTimer? _refreshTimer;

  public MainPage(AlarmStore store, IAlarmScheduler scheduler)
  {
    InitializeComponent();
    _store = store;
    _scheduler = scheduler;
    AlarmsList.ItemsSource = _alarms;
    LocalizationManager.Instance.LanguageChanged += OnLanguageChanged;
    UpdateLocalizedDate();
  }

  protected override async void OnAppearing()
  {
    base.OnAppearing();
    _refreshTimer ??= CreateRefreshTimer();
    _refreshTimer.Start();
    await LoadAlarmsAsync();
    await StartRequestedAlarmAsync();
  }

  protected override void OnDisappearing()
  {
    _refreshTimer?.Stop();
    base.OnDisappearing();
  }

  private IDispatcherTimer CreateRefreshTimer()
  {
    var timer = Dispatcher.CreateTimer();
    timer.Interval = TimeSpan.FromMinutes(1);
    timer.Tick += (_, _) =>
    {
      UpdateLocalizedDate();
      UpdateNextAlarm();
    };
    return timer;
  }

  private void OnLanguageChanged(object? sender, EventArgs e)
  {
    foreach (var alarm in _alarms)
      alarm.RefreshLocalizedText();
    UpdateLocalizedDate();
    UpdateNextAlarm();
  }

  private void UpdateLocalizedDate() =>
    TodayLabel.Text = DateTime.Now.ToString("dddd d MMMM", LocalizationManager.Instance.Culture);

  private async void OnSettingsClicked(object? sender, EventArgs e) =>
    await Navigation.PushModalAsync(new SettingsPage());

  private async Task LoadAlarmsAsync()
  {
    try
    {
      _alarms.Clear();
      foreach (var alarm in _store.Load().OrderBy(a => a.Time))
      {
        _alarms.Add(alarm);
        if (alarm.IsEnabled)
          await _scheduler.ScheduleAsync(alarm);
      }

      UpdateNextAlarm();
    }
    catch (Exception ex)
    {
      UpdateNextAlarm();
      await DisplayAlert(LocalizationManager.Instance["LoadFailed"], ex.Message, LocalizationManager.Instance["Okay"]);
    }
  }

  private async void OnAddAlarmClicked(object? sender, EventArgs e)
  {
    var editor = new AlarmEditorPage();
    await Navigation.PushModalAsync(editor);
    var alarm = await editor.Completion;
    if (alarm is null)
      return;

    _alarms.Add(alarm);
    PersistAlarms();
    if (alarm.IsEnabled)
    {
      try
      {
        await _scheduler.ScheduleAsync(alarm);
      }
      catch (Exception ex)
      {
        alarm.IsEnabled = false;
        PersistAlarms();
        await DisplayAlert(LocalizationManager.Instance["ScheduleFailed"], ex.Message, LocalizationManager.Instance["Okay"]);
      }
    }

    UpdateNextAlarm();
  }

  private async void OnAlarmToggled(object? sender, ToggledEventArgs e)
  {
    if (sender is not Switch toggle || toggle.BindingContext is not Alarm alarm)
      return;

    alarm.IsEnabled = e.Value;
    try
    {
      if (alarm.IsEnabled)
        await _scheduler.ScheduleAsync(alarm);
      else
        await _scheduler.CancelAsync(alarm.Id);

      PersistAlarms();
      UpdateNextAlarm();
    }
    catch (Exception ex)
    {
      alarm.IsEnabled = false;
      toggle.IsToggled = false;
      PersistAlarms();
      UpdateNextAlarm();
      await DisplayAlert(LocalizationManager.Instance["ChangeFailed"], ex.Message, LocalizationManager.Instance["Okay"]);
    }
  }

  private async void OnDeleteAlarmClicked(object? sender, EventArgs e)
  {
    if (sender is not Button button || button.BindingContext is not Alarm alarm)
      return;

    try
    {
      await _scheduler.CancelAsync(alarm.Id);
      _alarms.Remove(alarm);
      PersistAlarms();
      UpdateNextAlarm();
    }
    catch (Exception ex)
    {
      await DisplayAlert(LocalizationManager.Instance["DeleteFailed"], ex.Message, LocalizationManager.Instance["Okay"]);
    }
  }

  private void PersistAlarms() => _store.Save(_alarms);

  private void UpdateNextAlarm()
  {
    var next = _alarms
      .Where(a => a.IsEnabled)
      .Select(a => (Alarm: a, At: a.GetNextOccurrence(DateTimeOffset.Now)))
      .OrderBy(item => item.At)
      .FirstOrDefault();

    if (next.Alarm is null)
    {
      NextAlarmTimeLabel.Text = "--:--";
      NextAlarmDayLabel.Text = LocalizationManager.Instance["NoAlarm"];
      CountdownLabel.Text = LocalizationManager.Instance["AddFirstAlarm"];
      return;
    }

    NextAlarmTimeLabel.Text = next.At.ToLocalTime().ToString("HH:mm");
    NextAlarmDayLabel.Text = next.At.ToLocalTime().ToString("dddd d MMMM", LocalizationManager.Instance.Culture);
    var remaining = next.At - DateTimeOffset.Now;
    CountdownLabel.Text = remaining.TotalHours >= 1
      ? string.Format(
        LocalizationManager.Instance.Culture,
        LocalizationManager.Instance["HoursCountdown"],
        (int)remaining.TotalHours,
        remaining.Minutes)
      : string.Format(
        LocalizationManager.Instance.Culture,
        LocalizationManager.Instance["MinutesCountdown"],
        Math.Max(1, (int)remaining.TotalMinutes));
  }

  private async Task StartRequestedAlarmAsync()
  {
#if WINDOWS
    if (WindowsAlarmLaunch.TryGetAlarmId(out var alarmId))
    {
      var alarm = _alarms.FirstOrDefault(item => item.Id == alarmId);
      var soundStarted = await WindowsAlarmSound.StartAsync(alarm?.ResolveSoundPath());
      try
      {
        await DisplayAlert(
          LocalizationManager.Instance["RingingTitle"],
          soundStarted
            ? LocalizationManager.Instance["RingingMessage"]
            : LocalizationManager.Instance["CustomSoundFallback"],
          LocalizationManager.Instance["Stop"]);
      }
      finally
      {
        WindowsAlarmSound.Stop();
      }

      if (alarm is not null && alarm.RepeatDays.Count == 0)
      {
        alarm.IsEnabled = false;
        await _scheduler.CancelAsync(alarm.Id);
        PersistAlarms();
        UpdateNextAlarm();
      }
    }
#endif
  }
}
