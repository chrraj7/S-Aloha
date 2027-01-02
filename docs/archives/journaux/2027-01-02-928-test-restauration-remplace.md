# 2027-01-02 — Continuité : l'étape corrigée après la fin remplace son test de restauration (#928, partie 3)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : après la fin de l'opération (Réalisé), `PUT /api/continuity-exercises/{id}/steps/{stepId}/times`
  (`ExerciseOperationController.SetStepTimes`) remplace le test de restauration que l'étape a enregistré pour son CI
  (SCM-06), retrouvé par `ExerciseStepId` : résultat Réussi (Faite) ou Échoué (En échec), jour de la nouvelle fin à
  l'heure de l'organisation, enregistré au nom de qui corrige. Le test est remplacé sur place, sans doublon ; les autres
  tests du CI, saisis à la main ou d'une autre étape, ne bougent pas.
- **Pourquoi** : #928, option B de la décision du mainteneur du 2026-12-31 — après une correction de l'issue ou de la fin
  d'une étape, le CI gardait un test « Réussi » d'une étape devenue « En échec ». Dernière partie, après #1054 (reprise et
  durée mesurée) et #1058 (colonne `ExerciseStepId`).
- **Limite** : un test enregistré avant la colonne `ExerciseStepId` n'a pas de lien vers son étape et ne se retrouve pas,
  comme le dit la décision (pas de remplissage).
- **Fichiers** : `ExerciseOperationController.cs`, `ContinuityExercisesTests.cs`.
- **Documentation** : SCM-18 (cellule de statut).
- **Vérifié** : `ContinuityExercisesTests.SCM_06_SCM_18_l_etape_corrigee_apres_la_fin_remplace_son_test_de_restauration`
  — l'application corrigée En échec, finie 25 heures plus tard : son test est Échoué, à un jour postérieur, sans doublon ;
  le test de l'hôte et le test saisi sur le CI inchangés ; corrigée de nouveau Faite à sa première fin : Réussi, au
  premier jour. Rouge sur `main` bab0115 (« Strings differ »), vert sur la branche.
- **Commit** : correction de #928, partie 3.
