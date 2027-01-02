# 2027-01-02 — Continuité : une étape corrigée après coup recalcule la reprise et la durée mesurée (#928, partie 1)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `PUT /api/continuity-exercises/{id}/steps/{stepId}/times` (`ExerciseOperationController.SetStepTimes`)
  recalcule, à un format mesuré, ce qui dérive de l'étape corrigée. La reprise d'un service de sa carte, prononcée
  complète, repasse partielle si une étape de la carte n'est plus Faite ou Sans objet : remise en état vidée, entrée
  « Reprise repassée partielle » au journal, qui nomme le service et l'étape. Une reprise qui reste complète reprend pour
  remise en état la fin de la dernière étape Faite. Après la fin de l'opération (Réalisé), la durée mesurée de l'étape et
  sa marque « À revoir » (SCM-17) suivent ses instants ; une étape qui n'est plus Faite n'a plus de durée mesurée.
- **Pourquoi** : #928 — une étape corrigée « En échec » après la fin laissait la reprise complète, le service au
  niveau 5 et sa durée mesurée inchangée. Option B de la décision du mainteneur du 2026-12-31, avec sa précision : le
  recalcul ne rend jamais une reprise complète de lui-même ; une étape corrigée de nouveau en Faite laisse la reprise
  partielle, à prononcer de nouveau (SCM-14).
- **Reste** : le test de restauration déjà enregistré pour le CI de l'étape (SCM-06) n'est pas remplacé ; il demande la
  colonne `ExerciseStepId` de l'option B (migration de schéma additive), dans une PR à part.
- **Fichiers** : `ExerciseOperationController.cs`, `ContinuityExercisesTests.cs`.
- **Documentation** : SCM-18 (cellule de statut).
- **Vérifié** : `ContinuityExercisesTests.SCM_18_une_etape_corrigee_apres_coup_recalcule_la_reprise_et_la_duree_mesuree`
  — hôte corrigé de 3 à 2 h après la fin (durée mesurée 2, plus à revoir), application corrigée à 2 h 30 (durée 2,5, à
  revoir, remise en état déplacée), puis En échec (reprise partielle, remise en état vide, entrée au journal, plus de
  durée mesurée), puis de nouveau Faite (reprise toujours partielle). Rouge sur `main` 42fa497, vert sur la branche.
- **Commit** : correction de #928.
