# 2026-12-24 — Continuité des services : cinq reliquats « à venir » de la résilience devenus faux

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : dans la référence de la cartographie et de la résilience, les reliquats 🔜 des règles CAR-15 (durée
  mesurée lors d'une épreuve, « à revoir »), CAR-16 (plan d'exécution de plusieurs services, CI d'un cycle dans une
  vague) et CAR-17 (tests de restauration enregistrés par une épreuve) passent à ✅ (2026-12-21). Dans le modèle des
  exercices de la référence de la continuité, la nature du scénario (`ScenarioKind`, pour SCM-10) et la durée
  (`DurationHours`, pour SCM-17) aussi.
- **Pourquoi** : les règles citées sont ✅ dans leur référence (SCM-06, SCM-10, SCM-12, SCM-17), et le code les
  sert : `POST …/steps/{stepId}/duration-review` (`ContinuitySettings.cs:153`) appelé depuis la fiche de
  reconstruction du CI (`Reconstruction.jsx:49`) ; `InCycle` porté par chaque étape du plan
  (`ExercisePlan.cs:37`) ; `ExerciseRestorationTests.RecordAsync` appelé à la fin d'une opération conduite, exercice
  ou activation réelle (`ExerciseOperationController.cs:170`), et à la réalisation sans conduite
  (`ExerciseRealizationController.cs:100`) ; `ScenarioKind` lu par `ExerciseProgrammeController.cs` ;
  `DurationHours` posée à la fin de l'opération (`ExerciseOperationController.cs:145`).
- **Vérifié** : `grep` des routes et des fichiers ci-dessus ; l'édition anglaise ne porte pas ces références ;
  `python3 scripts/check-docs.py` sans erreur. Aucun code touché.
- **Commit** : marques fausses de la résilience et du modèle des exercices, F20 (plan d'action, point 3).
