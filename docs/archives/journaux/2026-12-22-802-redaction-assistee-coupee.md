# 2026-12-22 — Continuité : la fiche d'un exercice n'interroge plus la rédaction assistée coupée (#802)

- **Quoi** : `ExerciseDraft.jsx` ne lit les demandes (`GET /api/assisted-drafting/requests`) et les réglages
  (`GET /api/assisted-drafting/settings`) de la rédaction assistée que si `assisted-drafting` figure dans les
  fonctionnalités actives (`useFeatures`, OPT-04) ; les brouillons déjà là (propositions de l'exercice) se lisent
  toujours et restent à décider. Référence : SCM-50 de `gestion-de-la-continuite-des-services.md`.
- **Pourquoi** : depuis l'étape 7c de F20 (#794), toute fiche d'exercice ouverte par qui le mène appelait ces deux routes,
  absentes (404) tant que la fonctionnalité est coupée, son état par défaut : deux à quatre erreurs en console par page.
- **Vérifié** : test `ExerciseDraft.test.jsx` « la rédaction assistée coupée… (#802) », rouge avant la correction
  (`assistedDrafting.list` appelé), vert après. `AssistedDraft.jsx`, cité par l'issue, n'est pas en cause : ses deux
  appelants (`IncidentDetail.jsx`, `ProblemDetail.jsx`) ne le montent que la fonctionnalité active.
- **Commit** : correction de #802.
