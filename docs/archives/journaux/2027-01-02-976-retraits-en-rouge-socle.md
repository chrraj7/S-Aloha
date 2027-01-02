# 2027-01-02 — Interface : les retraits du socle et des pratiques ITIL passent en contour rouge (#976, partie 1)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : six boutons de retrait passent de `btn ghost small` à `btn ghost small danger` — « Retirer » une pièce
  jointe (`Attachments.jsx`), « Retirer le logo » (`Organisation.jsx`), « Retirer » du calendrier des changements
  (`ChangeSchedule.jsx`), « Détacher » un incident de son parent (`IncidentDetail.jsx`), « − Retirer le dernier »
  pourquoi (`FiveWhys.jsx`) et « × » d'un nœud de l'arbre des défaillances (`FtaTree.jsx`). Les actions voisines
  d'ajout (« + Joindre un fichier », « + Ajouter un pourquoi », « + cause ») gardent le bleu.
- **Pourquoi** : #976 — `frontend.md` § Design veut une suppression ou un retrait dans une rangée d'actions en contour
  rouge, jamais au bleu d'une action ordinaire. Option A de la
  [décision du mainteneur du 2027-01-02](https://github.com/tafarina-project/tafarina/issues/976#issuecomment-8306931200) :
  deux PR ; celle-ci porte le socle et les pratiques ITIL.
- **Reste** : configuration, continuité et demandes (`DiscoverySettings.jsx`, `ExerciseFindings.jsx`,
  `ExercisePlan.jsx`, `Preparation.jsx`, `RequestCatalog.jsx`), dans la seconde PR.
- **Fichiers** : les six composants, `Retraits.test.jsx`.
- **Vérifié** : `frontend/src/core/components/Retraits.test.jsx` (pièce jointe, cinq pourquoi, arbre des défaillances :
  retrait en `danger`, ajout voisin sans) — trois rouges sur `main` bab0115, verts sur la branche ; `npx vitest run`
  (806 verts), `npx vite build`.
- **Commit** : correction de #976, partie 1.
