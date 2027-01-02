# 2027-01-02 — Base de données : l'en-tête cite EF Core 11 (#1057)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : l'en-tête de `docs/reference/base-de-donnees.md` dit « Entity Framework Core 11 », au lieu de 10.
- **Pourquoi** : #1057 — le projet de l'API référence `Microsoft.EntityFrameworkCore` 11.0.1 et
  `Npgsql.EntityFrameworkCore.PostgreSQL` 11.0.0 (`backend/Tafarina.Api.csproj`), comme le dit déjà
  `architecture.md` (§ Pile).
- **Autres mentions** : `grep -rn "EF Core 1[0-9]\|Entity Framework Core 1[0-9]\|EF 1[0-9]" docs README.md` ne trouve,
  hors des archives, que des textes datés, laissés tels quels : la mise à niveau du 2026-10-16 dans `securite.md` et
  l'ADR-0022.
- **Fichiers** : `docs/reference/base-de-donnees.md`.
- **Vérifié** : `python3 scripts/check-docs.py` sans erreur.
- **Commit** : correction de #1057.
