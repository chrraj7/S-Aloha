# 2026-12-30 — Continuité : démarré, un exercice garde son type, son format, ses services et ses participants notés (SCM-12, SCM-04)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : à partir d'En cours, l'enregistrement de la fiche d'un exercice refuse (400) un changement de type, de
  format ou de services visés, et le retrait d'un participant dont la présence est notée. Une activation réelle En cours
  ajoute encore des services (SCM-16). La fiche grise ces champs et retire le bouton « Retirer » d'un participant
  dont la présence est notée.
- **Pourquoi** : SCM-12 dit le plan figé au démarrage, mais l'enregistrement de la fiche le supprimait (format non
  mesuré) ou le redressait (services changés), En cours comme Réalisé, et retirer puis rajouter un participant
  effaçait sa présence, que SCM-04 réserve à la correction de l'Admin avec un motif (#922).
- **Fichiers** : `ContinuityExercisesController.cs`, `RecordForm.jsx` (`readOnly` accepte une fonction de la fiche),
  `config.jsx` et `ExerciseDetail.jsx` du module, leurs tests.
- **Documentation** : `docs/reference/processus/gestion-de-la-continuite-des-services.md` (SCM-04, SCM-12).
- **Vérifié** : le test d'API échoue sur `main` (format changé En cours : 200) et passe avec la correction, ainsi que
  les 32 tests des exercices ; tests de l'interface du module et des composants communs verts.
- **Commit** : correction de #922, exercice démarré figé (SCM-12, SCM-04).
