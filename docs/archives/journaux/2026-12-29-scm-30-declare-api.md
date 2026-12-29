# 2026-12-29 — Continuité : le déclaré de la dernière évaluation NIS 2 au poste de pilotage, côté API (SCM-30)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : la lecture du poste de pilotage de la capacité de reconstruction (`GET /api/continuity/capacity`) rend le
  **déclaré** (`declared`) : une ligne par périmètre du champ, par nom, avec sa dernière évaluation NIS 2 validée
  (`assessment`, `null` sans évaluation validée) et, pour les thématiques « Continuité et reprise d'activité », « Gestion
  de crise » et « Exercices, tests et entraînements », dans cet ordre, leur score (`percent`), le nombre d'exigences de la
  thématique (`applicable`) et celui des réponses notées (`rated`). Le score est celui de la synthèse de l'évaluation
  (NIS-10), sur les exigences figées à sa validation (NIS-18) ; une thématique sans réponse notée n'a pas de score. Les noms
  des thématiques se comparent comme pour la preuve de la résilience, une structure importée pouvant les écrire autrement.
- **Pourquoi** : SCM-30 prévoit, à côté du calculé, le déclaré de la dernière évaluation NIS 2 validée du périmètre ; c'est
  la dernière partie du découpage, après les constats sans suite et les suites en retard (2026-12-29). L'API et la page en
  une seule PR auraient dépassé dix fichiers : la page, qui solde SCM-30, suit dans une PR à part.
- **Fichiers** : `ContinuityCapacityController.cs`, `ContinuityExercisesTests.cs`.
- **Documentation** : SCM-30 et la route du poste de pilotage dans la référence de la pratique, le plan d'action (étape 1
  de F20).
- **Vérifié** : test d'API
  `ContinuityExercisesTests.SCM_30_le_poste_de_pilotage_montre_le_declare_de_la_derniere_evaluation_NIS2_validee` (rien de
  validé : aucune évaluation ; une évaluation validée, continuité notée 3 et 0, crise 2, exercices non applicable : 50, 66,7
  et pas de score ; une évaluation plus récente encore en cours ne la remplace pas, validée elle la remplace ; l'évaluation
  validée d'un autre périmètre ne compte pas pour le site ; l'Admin, sur l'ensemble, voit chaque périmètre avec la sienne),
  rouge sur `main` (pas de champ `declared`), vert avec le changement.
- **Commit** : déclaré de la dernière évaluation NIS 2 validée au poste de pilotage, côté API (SCM-30).
