# 2027-01-01 — CMDB assistée : pas de relecture onglet caché (#1018, point 3)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : la page `/configuration/assisted` (`AssistedCmdb.jsx`) relit ses analyses toutes les 10 secondes tant
  qu'une analyse est En file ou En cours, mais seulement onglet visible (`document.hidden` faux) ; au retour sur
  l'onglet, elle les relit aussitôt si la dernière lecture date de plus de 10 secondes. Même règle que
  `core/useLive.js` (SCM-26).
- **Pourquoi** : #1018, point 3 — la relecture continuait onglet caché (6 lectures en 60 s à l'essai). Les points 1 et
  2 de l'issue sont corrigés par #1050.
- **Fichiers** : `AssistedCmdb.jsx`, un test (`AssistedCmdb.onglet.test.jsx`).
- **Documentation** : cellule de statut de CMA-01 (`cmdb-assistee.md`).
- **Vérifié** : `AssistedCmdb.onglet.test.jsx`, « une analyse en cours ne se relit pas onglet caché, et se relit au
  retour sur l'onglet » — rouge sur `main` c5791f8 (une lecture de plus pendant la minute onglet caché), vert avec le
  changement ; « un retour rapide sur l'onglet ne relit pas une liste lue il y a moins de 10 secondes » : vert.
  Tests des pages de la CMDB assistée : 14 verts ; tests d'interface complets : 799 verts ; `npx vite build` propre.
- **Commit** : correction de #1018 (point 3).
