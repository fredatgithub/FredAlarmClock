# Réveil

Application .NET MAUI de réveil pour Android et Windows.

## Fonctions actuelles

- Création d’alarmes ponctuelles ou répétées certains jours de la semaine.
- Activation, désactivation et suppression d’une alarme.
- Choix de la langue de l’application : français (par défaut), anglais, espagnol ou allemand.
- Sauvegarde locale des réglages.
- Déclenchement en arrière-plan avec reprise des alarmes après redémarrage Android.
- Sous Windows, une tâche planifiée relance l’application à l’heure prévue et joue une sonnerie système.

## Limites importantes

- Android doit être allumé. Le système peut demander l’autorisation des alarmes exactes; les réglages d’économie d’énergie de certains fabricants peuvent aussi retarder une alarme.
- Sous Windows, le PC doit être allumé ou en veille avec les minuteurs de réveil autorisés. Aucune application ne peut sonner si le PC est éteint. La session Windows doit être ouverte.
- La sonnerie Windows actuelle utilise le son système « Exclamation » en boucle. La sélection d’une musique, le rappel et le calcul ne sont pas encore implémentés.

## Lancer le projet

Ouvrir `AlarmClock.sln` dans Visual Studio avec les charges de travail .NET MAUI et Android installées. L’application cible `net9.0-android` et `net9.0-windows10.0.19041.0`.

## English

Réveil is a .NET MAUI alarm clock app for Android and Windows.

### Current features

- Create one-time alarms or alarms that repeat on selected days.
- Enable, disable, and delete alarms.
- Choose the app language: French (default), English, Spanish, or German.
- Save alarm settings locally.
- Ring in the background and restore alarms after an Android device restart.
- On Windows, a scheduled task relaunches the app at the alarm time and plays a system sound.

### Important limitations

- Android must be powered on. Exact-alarm permission may be required, and some manufacturers’ battery-saving settings may delay alarms.
- On Windows, the PC must be on or asleep with wake timers enabled. An app cannot ring while the PC is shut down, and the Windows user must be signed in.
- The current Windows alarm loops the system “Exclamation” sound. Custom music, snooze, and alarm-dismissal challenges are not implemented yet.

### Run the project

Open `AlarmClock.sln` in Visual Studio with the .NET MAUI and Android workloads installed. The app targets `net9.0-android` and `net9.0-windows10.0.19041.0`.