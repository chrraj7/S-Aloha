# 2027-01-01 — Historique d'une fiche : pagination sur `GET /api/audit` (#992)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  - `backend/Core/Audit/AuditController.cs` : avec `page`, `GET /api/audit` rend une page (`size`, 100 par défaut, 500 au plus) et le total dans `X-Total-Count` ; sans `page`, tout l'historique, comme les registres, pour les clients qui n'en demandent pas (application mobile). `origin` filtre par origine (OPT-08) et `GET /api/audit/origins` liste celles de toute la fiche.
  - `frontend/src/api.js` : `api.audit.page` et `api.audit.origins` remplacent `api.audit.list`.
  - `frontend/src/core/components/History.jsx` : pages de 100 entrées avec le composant `Pager` commun ; le filtre par origine porte sur tout l'historique, pas sur la page affichée.
  - Tests : `AuditTests.cs` (pages, réponse entière sans `page`, origines), `History.test.jsx` et `History.origin.test.jsx`.
- **Pourquoi** : éviter de renvoyer sans borne plusieurs années de traces sur les fiches très sollicitées — issue #992.
- **Vérifié** : `python3 scripts/changelog.py`, `python3 scripts/check-docs.py`, `python3 scripts/check-hygiene.py`. Compilation .NET et tests à confirmer par la CI GitHub de la PR.
- **Commit** : pagination de `GET /api/audit` et de l'onglet Historique (#992).
