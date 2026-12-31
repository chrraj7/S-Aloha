# 2026-12-31 — Continuité : un cycle de dépendances ne vide plus le dossier hors ligne (SCM-42)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : le dossier de reconstruction hors ligne range les CI d'un cycle de dépendances dans une vague commune,
  signalée (`inCycle`, « (cycle) » à l'impression, ligne de tête du CSV), comme le plan d'exécution d'un exercice
  (SCM-12) ; les CI hors du cycle suivent, avec leur durée, leur procédure, leur site de secours et leur propriétaire.
  La durée estimée du service reste « incomplète », faute d'ordre dans le cycle.
- **Pourquoi** : le dossier lisait les vagues du plan de reconstruction (CAR-16), vides dès qu'un cycle existe : il
  nommait les CI du cycle sans rien donner d'aucun CI du service (#929). Le plan de reconstruction de la fiche du service
  (CAR-16) garde son comportement : un cycle y est signalé, sans ordre.
- **Fichiers** : `Resilience.cs`, `OfflineKit.cs`, `OfflineKit.jsx`, `OfflineKit.test.jsx`, `ContinuityExercisesTests.cs`.
- **Documentation** : SCM-42.
- **Vérifié** : `SCM_42_un_cycle_de_dependances_ne_vide_pas_le_plan_du_dossier_hors_ligne`, rouge sur `main` (`items`
  vide), vert ensuite ; test d'interface du dossier imprimé avec un cycle.
- **Commit** : correction de #929.
