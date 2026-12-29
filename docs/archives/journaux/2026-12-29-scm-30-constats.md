# 2026-12-29 — Continuité : les constats sans suite et les suites en retard au poste de pilotage (SCM-30)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : le poste de pilotage de la capacité de reconstruction (Pilotage › Capacité de reconstruction,
  `GET /api/continuity/capacity`) montre les **constats sans suite** et les **suites en retard** (`findings`) : les
  constats des exercices non annulés du champ qui n'ont pas de suite (`open`), chaque exercice qui en porte, avec leur
  nombre (`exercises`), et les améliorations reliées à un constat dont l'échéance est passée, ni Réalisées ni
  Abandonnées (`late`, `improvements`), de l'échéance la plus ancienne à la plus récente. Le calcul est celui des
  indicateurs de la continuité (SCM-33) et de la preuve NIS 2 (SCM-24). La page le dit en une ligne, sous les
  périmètres exercés en crise ; chaque exercice mène à sa fiche, chaque amélioration à la sienne.
- **Pourquoi** : SCM-30 prévoit, dans l'organisation, les constats sans suite et les suites en retard ; c'est la suite
  du découpage, après les périmètres exercés en crise (2026-12-29). Reste le déclaré de la dernière évaluation NIS 2.
- **Fichiers** : `ContinuityCapacityController.cs`, `ReconstructionCapacity.jsx`, leurs tests.
- **Documentation** : SCM-30 et la route du poste de pilotage dans la référence de la pratique, `frontend.md`, le plan
  d'action (étape 1 de F20).
- **Vérifié** : test d'API
  `ContinuityExercisesTests.SCM_30_le_poste_de_pilotage_montre_les_constats_sans_suite_et_les_suites_en_retard` (deux
  constats sans suite sur une Crise réalisée : 2, l'exercice nommé ; l'un accepté, l'autre suivi d'une amélioration sans
  échéance : rien ; l'échéance passée : une suite en retard ; l'amélioration Réalisée : plus rien ; le constat d'un
  exercice annulé ne compte pas), rouge sur `main` (pas de champ `findings`), vert avec le changement ; deux tests
  d'interface dans `ReconstructionCapacity.test.jsx`, rouges sans le changement de la page.
- **Commit** : constats sans suite et suites en retard au poste de pilotage de la capacité de reconstruction (SCM-30).
