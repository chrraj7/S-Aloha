# 2027-01-02 — Interface : les retraits d'un clic se confirment, l'élément nommé (#943)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : la croix d'une relation de CI (`ConfigurationItemDetail.jsx`, `Relations`), d'un lien (`LinkedItems.jsx`)
  et d'une preuve d'évaluation (`Questionnaire.jsx`), et « Retirer » d'une pièce jointe (`Attachments.jsx`) et d'une
  période de gel (`ChangeSchedule.jsx`, `Freezes`) ouvrent `confirmAction` : le titre nomme l'élément retiré
  (« Retirer la relation « dépend de » vers CI-2026-0004 ? »), le bouton « Retirer » est rouge, « Annuler » ne retire
  rien. Aucun appel d'API nouveau.
- **Pourquoi** : #943 — une relation de CI, qui porte la carte, l'impact et l'ordre de reconstruction, disparaissait au
  premier clic. Option A de la
  [décision du mainteneur du 2027-01-02](https://github.com/tafarina-project/tafarina/issues/943#issuecomment-8306929288).
  Les catégories, aussi citées par l'issue, se confirmaient déjà (`Categories.jsx`) ; de même les tâches, identifiants
  et fins de support de la découverte et les éléments d'un projet.
- **Fichiers** : les cinq composants, `Attachments.test.jsx` (le retrait passe par la boîte), `Retraits.confirmes.test.jsx`,
  `frontend.md`.
- **Vérifié** : `frontend/src/core/components/Retraits.confirmes.test.jsx` (lien, relation de CI, période de gel, preuve :
  « Annuler » ne retire rien, « Retirer » retire) et `Attachments.test.jsx` — cinq rouges sur `main` 782032a, verts sur
  la branche ; suite Vitest entière verte.
- **Commit** : correction de #943.
