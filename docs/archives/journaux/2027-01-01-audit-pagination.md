# 2027-01-01 — Historique d'une fiche : pagination sur `GET /api/audit` (#992)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  - `backend/Core/Audit/AuditController.cs` : ajout de `page` (défaut 1) et `size` (défaut 100, maximum 500) avec en-tête `X-Total-Count` et `Skip`/`Take` côté SQL avant `MaskLinksAsync`.
  - `frontend/src/api.js` : ajout de `api.audit.page(type, id, page, size)` conservant `api.audit.list`.
  - `frontend/src/core/components/History.jsx` : affichage par pages de 100 entrées avec le composant `Pager` commun (repli compatible si `api.audit.page` est absent dans un mock).
  - `tests/Tafarina.Api.Tests/AuditTests.cs` : test `SOC_20_audit_pagine_avec_X_Total_Count`.
- **Pourquoi** : éviter de renvoyer sans borne plusieurs années de traces sur les fiches très sollicitées — issue #992.
- **Vérifié** : `python3 scripts/changelog.py`, `python3 scripts/check-docs.py`, `python3 scripts/check-hygiene.py`. Compilation .NET et tests à confirmer par la CI GitHub de la PR.
- **Commit** : pagination de `GET /api/audit` et de l'onglet Historique (#992).
