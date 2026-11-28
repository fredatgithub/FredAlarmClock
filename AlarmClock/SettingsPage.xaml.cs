namespace AlarmClock;

public partial class SettingsPage : ContentPage
{
  public SettingsPage()
  {
    InitializeComponent();
    var languages = LocalizationManager.Instance.Languages.ToList();
    LanguagePicker.ItemsSource = languages;
    LanguagePicker.ItemDisplayBinding = new Binding(nameof(LanguageOption.DisplayName));
    LanguagePicker.SelectedItem = languages
      .First(option => option.Language == LocalizationManager.Instance.CurrentLanguage);
  }

  private async void OnSaveClicked(object? sender, EventArgs e)
  {
    if (LanguagePicker.SelectedItem is not LanguageOption selectedLanguage)
    {
      await DisplayAlert(
        LocalizationManager.Instance["Settings"],
        LocalizationManager.Instance["ChooseLanguageError"],
        LocalizationManager.Instance["Okay"]);
      return;
    }

    LocalizationManager.Instance.SetLanguage(selectedLanguage.Language);
    await Navigation.PopModalAsync();
  }

  private async void OnCancelClicked(object? sender, EventArgs e) =>
    await Navigation.PopModalAsync();
}
