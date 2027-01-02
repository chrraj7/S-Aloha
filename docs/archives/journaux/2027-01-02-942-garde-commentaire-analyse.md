# 2027-01-02 — Interface : le commentaire et l'analyse de cause racine gardent une saisie commencée (#942, partie 2)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : le commentaire (`Comments.jsx`) et l'analyse de cause racine d'un problème (`ProblemDetail.jsx`, `Rca`)
  posent `useUnsavedGuard` tant que leur champ a changé : quitter la page (lien, palette, déconnexion, onglet du
  navigateur) demande confirmation. Leurs onglets se démontent au changement : `unsavedGuard.js` compte aussi ces
  saisies-là, et `RecordDetail.jsx` demande confirmation avant de changer d'onglet (`confirmTabChange`) ; ouvrir une
  autre analyse ou en démarrer une autre la demande aussi. L'onglet Informations, gardé monté, ne la demande pas.
- **Pourquoi** : #942 — un commentaire écrit puis un changement d'onglet perdait le texte sans question. Option A de la
  [décision du mainteneur du 2027-01-02](https://github.com/tafarina-project/tafarina/issues/942#issuecomment-8306929896),
  seconde PR.
- **Reste** : les pages de réglages. L'espace Réglages en compte une douzaine, chacune avec son propre état (plateforme,
  organisation, fonctions optionnelles, continuité, découverte, référentiel, catégories, préférences…) : les garder
  toutes dépasserait le plafond de dix fichiers d'une PR. Le découpage est proposé sur l'issue.
- **Fichiers** : `unsavedGuard.js`, `Comments.jsx`, `RecordDetail.jsx`, `ProblemDetail.jsx`,
  `ProblemDetail.saisie.test.jsx`, `frontend.md`.
- **Vérifié** : `frontend/src/modules/problem-management/pages/ProblemDetail.saisie.test.jsx` (commentaire commencé :
  changement d'onglet et départ ; analyse commencée : changement d'onglet, autre méthode, puis enregistrée ; témoin
  sans saisie) — deux rouges sur `main` 782032a, trois verts sur la branche ; suite Vitest entière verte.
- **Commit** : correction de #942, partie 2.
