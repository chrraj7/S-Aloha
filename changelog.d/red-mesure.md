### Ajouté

- **Rédaction assistée, mesure** (F17, étape 4 ; RED-11). Dans Administration › Fonctionnalités optionnelles › Rédaction assistée, la mesure par tâche sur 30 et 90 jours :
  - brouillons acceptés tels quels, corrigés (avec la part moyenne du texte retouchée), rejetés, expirés ;
  - brouillons écartés par la validation (forme, faits absents des sources) ;
  - demandes terminées et en échec, et leur durée ;
  - pour les articles, la part publiée dans les 30 jours.

  Une tâche surtout rejetée est signalée. Les gestionnaires lisent les décisions dans le reporting, onglet Fonctionnalités assistées, pour leurs périmètres (REP-70). Pendant la préparation, l'écran donne la durée habituelle d'une demande.
- **Jeu d'essai de la rédaction assistée** (RED-12) : `demo/donnees/redaction-assistee.json`, 30 incidents résolus et 6 incidents majeurs fictifs, avec les faits que chaque brouillon doit reprendre. La mesure sur un vrai modèle se lance par `RED_CALIBRATION_URL` (`tests/SAloha.Features.Tests/DraftingCalibrationTests.cs`).
