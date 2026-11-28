# Réveil

Application .NET MAUI de réveil pour Android et Windows.

## Fonctions actuelles

- Création d’alarmes ponctuelles ou répétées certains jours de la semaine.
- Activation, désactivation et suppression d’une alarme.
- Sauvegarde locale des réglages.
- Déclenchement en arrière-plan avec reprise des alarmes après redémarrage Android.
- Sous Windows, une tâche planifiée relance l’application à l’heure prévue et joue une sonnerie système.

## Limites importantes

- Android doit être allumé. Le système peut demander l’autorisation des alarmes exactes; les réglages d’économie d’énergie de certains fabricants peuvent aussi retarder une alarme.
- Sous Windows, le PC doit être allumé ou en veille avec les minuteurs de réveil autorisés. Aucune application ne peut sonner si le PC est éteint. La session Windows doit être ouverte.
- La sonnerie Windows actuelle utilise le son système « Exclamation » en boucle. La sélection d’une musique, le rappel et le calcul ne sont pas encore implémentés.

## Lancer le projet

Ouvrir `AlarmClock.sln` dans Visual Studio avec les charges de travail .NET MAUI et Android installées. L’application cible `net9.0-android` et `net9.0-windows10.0.19041.0`.