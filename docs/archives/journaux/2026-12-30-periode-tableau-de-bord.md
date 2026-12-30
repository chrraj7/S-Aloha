# 2026-12-30 — Tableau de bord : période bornée (REP-09)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : la période d'un onglet du tableau de bord va d'un jour à deux ans, le début avant la fin, entre 2000 et 2100 ;
  sinon, 400 avec le motif.
- **Pourquoi** : un onglet rend un point par jour : la période borne la taille de la réponse.
- **Fichiers** : `DashboardPeriod.cs` (nouveau), `DashboardController.cs`, `DashboardTests.cs`.
- **Documentation** : REP-09 dans `reporting.md`, compte des règles dans `processus/readme.md`.
- **Vérifié** : un test dans `DashboardTests.cs`, sept périodes sur chacun des sept onglets.
- **Commit** : période du tableau de bord bornée à deux ans (REP-09).
