# 2027-01-01 — Interface : une lecture des notifications et des périmètres par page (#962)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : les deux cloches du gabarit (`Layout.jsx`, rail et barre mobile) partagent une lecture des
  notifications (`NotificationBell.jsx`) : une requête à l'ouverture, puis chaque minute tant que l'onglet est
  visible, et au retour sur l'onglet si la dernière date de plus d'une minute, comme `useLive`. Après un geste
  (notification ouverte, « Tout marquer lu »), une lecture neuve. `usePerimeters` garde, en plus de la réponse, la
  demande en cours : les formulaires montés ensemble attendent la même ; un échec n'est pas gardé.
- **Pourquoi** : #962 — chaque cloche lisait `/notifications` et se relisait chaque minute, onglet caché compris ;
  deux ou trois demandes de `/perimeters` par page.
- **Fichiers** : `NotificationBell.jsx`, `usePerimeters.js`, leurs tests.
- **Documentation** : `frontend.md`, ligne de la cloche.
- **Vérifié** : `NotificationBell.test.jsx` — deux cloches, une lecture ; aucune relecture onglet caché, une au
  retour. `usePerimeters.test.jsx` (nouveau) — trois formulaires, une lecture ; après un échec, liste vide et nouvelle
  demande à la page suivante. Rouges sur `main` c6018f3 (deux lectures des notifications, trois des périmètres),
  verts avec le changement. Suite de l'interface : 782 tests verts ; `vite build` sans erreur.
- **Commit** : correction de #962.
