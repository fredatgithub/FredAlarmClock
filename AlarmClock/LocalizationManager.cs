using System.ComponentModel;
using System.Globalization;

namespace AlarmClock;

public enum AppLanguage
{
  French,
  English,
  Spanish,
  German
}

public sealed record LanguageOption(AppLanguage Language, string DisplayName);

public sealed class LocalizationManager : INotifyPropertyChanged
{
  private const string LanguagePreferenceKey = "app_language";

  private static readonly string[] LanguageNames = ["Français", "English", "Español", "Deutsch"];
  private static readonly string[] CultureNames = ["fr-FR", "en-US", "es-ES", "de-DE"];
  private static readonly IReadOnlyDictionary<string, string[]> Text = new Dictionary<string, string[]>
  {
    ["AppTitle"] = ["RÉVEIL", "ALARM CLOCK", "DESPERTADOR", "WECKER"],
    ["Greeting"] = ["Bonjour", "Good morning", "Buenos días", "Guten Morgen"],
    ["UpcomingAlarm"] = ["PROCHAIN RÉVEIL", "NEXT ALARM", "PRÓXIMA ALARMA", "NÄCHSTER WECKER"],
    ["NoAlarm"] = ["Aucune alarme", "No alarm set", "No hay alarmas", "Kein Wecker"],
    ["AddFirstAlarm"] = ["Ajoutez votre premier réveil", "Add your first alarm", "Añade tu primera alarma", "Erstelle deinen ersten Wecker"],
    ["MyAlarms"] = ["Mes alarmes", "My alarms", "Mis alarmas", "Meine Wecker"],
    ["AddAlarm"] = ["+ Ajouter", "+ Add", "+ Añadir", "+ Hinzufügen"],
    ["EmptyTitle"] = ["Pas encore de réveil", "No alarms yet", "Aún no hay alarmas", "Noch keine Wecker"],
    ["EmptyDescription"] = ["Appuyez sur « Ajouter » pour créer votre première alarme.", "Tap “Add” to create your first alarm.", "Pulsa «Añadir» para crear tu primera alarma.", "Tippe auf „Hinzufügen“, um deinen ersten Wecker zu erstellen."],
    ["DeleteAlarm"] = ["Supprimer", "Delete", "Eliminar", "Löschen"],
    ["OneTime"] = ["Une seule fois", "Once", "Una vez", "Einmalig"],
    ["CreateAlarm"] = ["Créer une alarme", "Create an alarm", "Crear una alarma", "Wecker erstellen"],
    ["AlarmName"] = ["Nom", "Name", "Nombre", "Name"],
    ["NamePlaceholder"] = ["Ex. Travail", "e.g. Work", "p. ej., Trabajo", "z. B. Arbeit"],
    ["Repeat"] = ["Répéter", "Repeat", "Repetir", "Wiederholen"],
    ["NoDaySelected"] = ["Aucun jour sélectionné = alarme ponctuelle", "No days selected = one-time alarm", "Sin días seleccionados = alarma puntual", "Keine Tage ausgewählt = einmaliger Wecker"],
    ["AlarmToneTitle"] = ["Sonnerie", "Alarm sound", "Tono de alarma", "Weckton"],
    ["DefaultAlarmSound"] = ["Sonnerie par défaut", "Default alarm sound", "Sonido de alarma predeterminado", "Standard-Weckton"],
    ["ChooseMusic"] = ["Choisir un fichier audio", "Choose an audio file", "Elegir un archivo de audio", "Audiodatei auswählen"],
    ["UseDefaultSound"] = ["Utiliser la sonnerie par défaut", "Use the default sound", "Usar el sonido predeterminado", "Standardsound verwenden"],
    ["UnsupportedAudioFile"] = ["Choisissez un fichier MP3, WAV, M4A, AAC ou OGG.", "Choose an MP3, WAV, M4A, AAC, or OGG file.", "Elige un archivo MP3, WAV, M4A, AAC u OGG.", "Wähle eine MP3-, WAV-, M4A-, AAC- oder OGG-Datei."],
    ["SoundSelectionFailed"] = ["Sélection audio impossible", "Could not select audio", "No se pudo seleccionar el audio", "Audioauswahl fehlgeschlagen"],
    ["InvalidSoundPath"] = ["Le nom du fichier audio enregistré est incorrect.", "The saved audio filename is invalid.", "El nombre del archivo de audio guardado no es válido.", "Der gespeicherte Audiodateiname ist ungültig."],
    ["CustomSoundFallback"] = ["Le fichier audio choisi n’a pas pu être lu. La sonnerie par défaut sera utilisée.", "The selected audio could not be played. The default alarm sound will be used.", "No se pudo reproducir el audio seleccionado. Se usará el sonido predeterminado.", "Die ausgewählte Audiodatei konnte nicht abgespielt werden. Der Standard-Weckton wird verwendet."],
    ["Cancel"] = ["Annuler", "Cancel", "Cancelar", "Abbrechen"],
    ["Save"] = ["Enregistrer", "Save", "Guardar", "Speichern"],
    ["Settings"] = ["Paramètres", "Settings", "Ajustes", "Einstellungen"],
    ["LanguageSettings"] = ["Langue", "Language", "Idioma", "Sprache"],
    ["SelectLanguage"] = ["Choisissez la langue de l’application", "Choose the app language", "Elige el idioma de la aplicación", "Wähle die Sprache der App"],
    ["FrenchDefault"] = ["Le français est utilisé par défaut.", "French is the default language.", "El francés es el idioma predeterminado.", "Französisch ist die Standardsprache."],
    ["ChooseLanguageError"] = ["Choisissez une langue avant d’enregistrer.", "Select a language before saving.", "Selecciona un idioma antes de guardar.", "Wähle vor dem Speichern eine Sprache aus."],
    ["LoadFailed"] = ["Chargement impossible", "Could not load alarms", "No se pudieron cargar las alarmas", "Wecker konnten nicht geladen werden"],
    ["ScheduleFailed"] = ["Alarme non programmée", "Alarm not scheduled", "Alarma no programada", "Wecker nicht geplant"],
    ["ChangeFailed"] = ["Modification impossible", "Could not update alarm", "No se pudo actualizar la alarma", "Wecker konnte nicht geändert werden"],
    ["DeleteFailed"] = ["Suppression impossible", "Could not delete alarm", "No se pudo eliminar la alarma", "Wecker konnte nicht gelöscht werden"],
    ["RingingTitle"] = ["Réveil", "Alarm", "Alarma", "Wecker"],
    ["RingingMessage"] = ["Votre réveil sonne.", "Your alarm is ringing.", "La alarma está sonando.", "Dein Wecker klingelt."],
    ["Stop"] = ["Arrêter", "Stop", "Detener", "Stoppen"],
    ["Okay"] = ["OK", "OK", "Aceptar", "OK"],
    ["HoursCountdown"] = ["Dans {0} h {1:D2}", "In {0} hr {1:D2}", "En {0} h {1:D2}", "In {0} Std. {1:D2}"],
    ["MinutesCountdown"] = ["Dans {0} min", "In {0} min", "En {0} min", "In {0} Min."],
    ["DefaultAlarmLabel"] = ["Réveil", "Alarm", "Alarma", "Wecker"],
    ["StoredAlarmsCorrupt"] = ["Les alarmes enregistrées sont illisibles.", "The saved alarms could not be read.", "No se pudieron leer las alarmas guardadas.", "Die gespeicherten Wecker konnten nicht gelesen werden."],
    ["NextOccurrenceError"] = ["Impossible de calculer la prochaine occurrence de l’alarme.", "Could not calculate the next alarm occurrence.", "No se pudo calcular la próxima alarma.", "Der nächste Weckzeitpunkt konnte nicht berechnet werden."],
    ["AndroidNotificationsPermissionRequired"] = ["Autorisez les notifications pour pouvoir arrêter facilement une alarme en cours.", "Allow notifications so you can easily stop a ringing alarm.", "Permite las notificaciones para poder detener fácilmente una alarma.", "Erlaube Benachrichtigungen, damit du einen klingelnden Wecker einfach ausschalten kannst."],
    ["AndroidAlarmServiceUnavailable"] = ["Le service d’alarmes Android est indisponible.", "The Android alarm service is unavailable.", "El servicio de alarmas de Android no está disponible.", "Der Android-Weckerdienst ist nicht verfügbar."],
    ["AndroidExactAlarmPermissionRequired"] = ["Autorisez les alarmes exactes dans les réglages Android, puis réactivez cette alarme.", "Allow exact alarms in Android settings, then enable this alarm again.", "Permite las alarmas exactas en los ajustes de Android y vuelve a activar esta alarma.", "Erlaube genaue Alarme in den Android-Einstellungen und aktiviere diesen Wecker erneut."],
    ["AndroidPendingIntentUnavailable"] = ["Impossible de créer le déclencheur d’alarme Android.", "Could not create the Android alarm trigger.", "No se pudo crear la activación de la alarma de Android.", "Der Android-Weckerauslöser konnte nicht erstellt werden."],
    ["AlarmActionUnavailable"] = ["Impossible de préparer le bouton d’arrêt de l’alarme.", "Could not prepare the alarm stop action.", "No se pudo preparar la acción para detener la alarma.", "Die Aktion zum Ausschalten des Weckers konnte nicht vorbereitet werden."],
    ["AlarmNotificationUnavailable"] = ["Impossible de créer la notification de l’alarme.", "Could not create the alarm notification.", "No se pudo crear la notificación de alarma.", "Die Wecker-Benachrichtigung konnte nicht erstellt werden."],
    ["AndroidNotificationServiceUnavailable"] = ["Le service de notifications Android est indisponible.", "The Android notification service is unavailable.", "El servicio de notificaciones de Android no está disponible.", "Der Android-Benachrichtigungsdienst ist nicht verfügbar."],
    ["AlarmNotificationChannel"] = ["Alarmes en cours", "Active alarms", "Alarmas activas", "Aktive Wecker"],
    ["AlarmNotificationDescription"] = ["Notification affichée pendant la sonnerie d’une alarme.", "Notification shown while an alarm is ringing.", "Notificación que se muestra mientras suena una alarma.", "Benachrichtigung, die während eines klingelnden Weckers angezeigt wird."],
    ["NoAlarmToneAvailable"] = ["Aucune sonnerie n’est disponible sur cet appareil.", "No alarm sound is available on this device.", "No hay ningún tono de alarma disponible en este dispositivo.", "Auf diesem Gerät ist kein Weckton verfügbar."],
    ["AudioConfigurationFailed"] = ["Impossible de configurer la sonnerie de l’alarme.", "Could not configure the alarm sound.", "No se pudo configurar el sonido de la alarma.", "Der Weckton konnte nicht eingerichtet werden."],
    ["WindowsTaskSchedulerUnavailable"] = ["Le Planificateur de tâches Windows est indisponible.", "Windows Task Scheduler is unavailable.", "El Programador de tareas de Windows no está disponible.", "Die Windows-Aufgabenplanung ist nicht verfügbar."],
    ["WindowsTaskSchedulerStartFailed"] = ["Impossible de démarrer le Planificateur de tâches Windows.", "Could not start Windows Task Scheduler.", "No se pudo iniciar el Programador de tareas de Windows.", "Die Windows-Aufgabenplanung konnte nicht gestartet werden."],
    ["WindowsTaskDescription"] = ["Réveil : {0}", "Alarm: {0}", "Alarma: {0}", "Wecker: {0}"],
    ["WindowsExecutableUnavailable"] = ["Impossible de déterminer le chemin de l’application.", "Could not determine the application path.", "No se pudo determinar la ruta de la aplicación.", "Der Anwendungspfad konnte nicht ermittelt werden."],
    ["WindowsScheduleFailed"] = ["Windows n’a pas pu programmer cette alarme : {0}", "Windows could not schedule this alarm: {0}", "Windows no pudo programar esta alarma: {0}", "Windows konnte diesen Wecker nicht planen: {0}"],
    ["WindowsScheduleDenied"] = ["Windows a refusé la programmation de cette alarme : {0}", "Windows denied scheduling this alarm: {0}", "Windows rechazó la programación de esta alarma: {0}", "Windows hat die Planung dieses Weckers abgelehnt: {0}"],
    ["WindowsDeleteFailed"] = ["Windows n’a pas pu supprimer cette alarme : {0}", "Windows could not delete this alarm: {0}", "Windows no pudo eliminar esta alarma: {0}", "Windows konnte diesen Wecker nicht löschen: {0}"],
    ["WindowsSoundFailed"] = ["Windows n’a pas pu démarrer la sonnerie.", "Windows could not start the alarm sound.", "Windows no pudo iniciar el sonido de alarma.", "Windows konnte den Weckton nicht starten."],
  };

  private static readonly LocalizationManager Singleton = new();
  private AppLanguage _language;

  private LocalizationManager()
  {
    var savedLanguage = Preferences.Default.Get(LanguagePreferenceKey, AppLanguage.French.ToString());
    _language = Enum.TryParse(savedLanguage, out AppLanguage parsedLanguage) &&
      Enum.IsDefined(parsedLanguage)
      ? parsedLanguage
      : AppLanguage.French;

    Languages =
    [
      new(AppLanguage.French, LanguageNames[(int)AppLanguage.French]),
      new(AppLanguage.English, LanguageNames[(int)AppLanguage.English]),
      new(AppLanguage.Spanish, LanguageNames[(int)AppLanguage.Spanish]),
      new(AppLanguage.German, LanguageNames[(int)AppLanguage.German])
    ];
  }

  public static LocalizationManager Instance => Singleton;
  public IReadOnlyList<LanguageOption> Languages { get; }
  public AppLanguage CurrentLanguage => _language;
  public CultureInfo Culture => CultureInfo.GetCultureInfo(CultureNames[(int)_language]);

  public event PropertyChangedEventHandler? PropertyChanged;
  public event EventHandler? LanguageChanged;

  public string this[string key] => Text.TryGetValue(key, out var translations)
    ? translations[(int)_language]
    : throw new KeyNotFoundException($"No translation exists for '{key}'.");

  public string GetShortDayName(DayOfWeek day) =>
    Culture.DateTimeFormat.GetAbbreviatedDayName(day).TrimEnd('.');

  public void SetLanguage(AppLanguage language)
  {
    if (!Enum.IsDefined(language))
      throw new ArgumentOutOfRangeException(nameof(language));
    if (_language == language)
      return;

    Preferences.Default.Set(LanguagePreferenceKey, language.ToString());
    _language = language;
    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
    LanguageChanged?.Invoke(this, EventArgs.Empty);
  }
}
