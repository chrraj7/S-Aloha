# 2027-01-01 — Registres : erreur de chargement effacée, « Réessayer » (#946)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  - `frontend/src/core/components/RecordList.jsx` : l'erreur est remise à vide au départ de chaque chargement ; bouton « Réessayer » dans le message, qui relance le même chargement ; un `TypeError` de `fetch` (serveur injoignable) devient « Le serveur ne répond pas : vérifier la connexion, puis réessayer. ».
  - `frontend/src/core/components/RecordList.f15.test.jsx` : deux tests, rouges sur `main`.
  - `docs/reference/frontend.md` § Registre commun.
- **Pourquoi** : `setError` n'était jamais remis à vide, les lignes d'un filtre réussi s'affichaient sous « Une erreur est survenue (500) », sans moyen de relancer — issue #946.
- **Vérifié** : `npx vitest run` (723 verts), `npx vite build`, `scripts/check-docs.py`, `scripts/check-hygiene.py`.
- **Commit** : correction de #946.
