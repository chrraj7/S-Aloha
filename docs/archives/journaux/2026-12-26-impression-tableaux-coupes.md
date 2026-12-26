# 2026-12-26 — Impression : les longs tableaux se coupent entre deux lignes

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : à l'impression, un tableau (et la carte qui le porte) se coupe entre deux lignes, son en-tête répété ;
  une ligne ne se coupe pas, et un titre ne reste pas seul en bas de feuille (`styles.css`, bloc `@media print`). Le
  dossier hors ligne écrit « RTO cible : — » sans unité quand la cible manque, et « 4 h » comme les durées sinon
  (`OfflineKit.jsx`).
- **Pourquoi** : issue #828, points 2 et 3. Un tableau plus haut que le reste de la feuille partait en entier à la
  suivante : feuilles presque blanches, titre d'un service seul sur sa feuille. Le point 1 (plan d'exécution imprimé :
  masquer la navigation, colonnes à remplir à la main, ou page « à imprimer ») demande un choix d'interface : dossier
  de décision sur l'issue.
- **Vérifié** : tests d'interface `OfflineKit.test.jsx` (« #828 : un service sans cible… », rouge sur `main`, vert
  après ; « #828 : les cibles se lisent… ») ; mesure en Chromium (`emulateMedia('print')`, PDF A4) du dossier hors
  ligne d'essai (4 services de 12 à 21 CI, 20 points de préparation) : 18 feuilles sur `main`, dont trois où le titre
  d'un service est seul, 11 après, chaque titre suivi de ses premières lignes ; `npx vitest run`, `npx vite build`,
  `python3 scripts/check-docs.py` sans erreur.
- **Commit** : correction de #828 (points 2 et 3).
