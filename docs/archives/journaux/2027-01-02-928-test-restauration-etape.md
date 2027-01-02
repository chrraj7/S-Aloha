# 2027-01-02 — Continuité : un test de restauration d'exercice garde son étape (#928, partie 2)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `RestorationTest` reçoit `ExerciseStepId`, nullable et indexé, que `ExerciseRestorationTests.RecordAsync`
  remplit pour chaque test enregistré par une étape (réalisation sans conduite et fin d'une opération, SCM-06). Un test
  saisi sur le CI (`POST /api/configuration-items/{id}/restoration-tests`) n'en a pas. Migration de schéma additive
  `RestorationTestExerciseStep` : une colonne et son index, aucune donnée touchée, sans remplissage.
- **Pourquoi** : #928, option B de la décision du mainteneur du 2026-12-31 — le test enregistré pour le CI d'une étape
  n'avait aucun lien vers elle (CI, date, commentaire « Exercice EXE-… ») ; il faut le retrouver pour le remplacer
  quand l'issue de l'étape est corrigée après la fin.
- **Découpage** : ce changement et le remplacement du test lui-même (`SetStepTimes`, cellule de statut de SCM-18, note
  de version) dépasseraient ensemble dix fichiers ; le remplacement suit dans une PR à part, après la fusion de
  celle-ci. Rien ne change à l'écran tant qu'il n'est pas fait.
- **Limite connue** (décision) : les tests enregistrés avant la migration n'ont pas d'étape et ne seront pas remplacés.
- **Fichiers** : `Entities.cs` (`RestorationTest`), `ExerciseRestorationTests.cs`, `AppDbContext.cs` (index), la
  migration (trois fichiers), `ContinuityExercisesTests.cs`.
- **Documentation** : `base-de-donnees.md`, tableau des migrations.
- **Vérifié** : `ContinuityExercisesTests.SCM_06_un_test_de_restauration_d_exercice_garde_son_etape` — après la fin
  d'une opération, le test de chaque CI porte l'étape qui l'a enregistré, un test saisi sur le CI n'en porte pas. Ne
  compile pas sur `main` 43fa544 (`ExerciseStepId` absent), vert sur la branche.
- **Commit** : correction de #928, partie 2.
