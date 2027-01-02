# 2027-01-02 — Interface : la boîte d'étape et le formulaire de création gardent une saisie commencée (#942, partie 1)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `core/unsavedGuard.js` compte les saisies modifiées au lieu d'un drapeau unique (un seul jeu
  d'écouteurs, une seule question par départ). La boîte d'étape (`RecordActions.jsx`, étapes, actions et transition
  forcée) ne se ferme plus au clic sur le fond quand un champ ou le motif est commencé, Échap demande confirmation,
  et quitter la page pendant la saisie aussi. Le formulaire de création (`RecordList.jsx`) commencé est gardé :
  lien, palette, onglet et « ← Retour au registre » demandent confirmation ; les valeurs proposées par l'API ne
  comptent pas comme saisie.
- **Pourquoi** : #942 — hors de la fiche, une saisie se perdait sans avertissement. Option A de la
  [décision du mainteneur du 2027-01-02](https://github.com/tafarina-project/tafarina/issues/942#issuecomment-8306929896) :
  deux PR ; celle-ci porte le compteur et les deux boîtes.
- **Reste** : commentaire, analyse et réglages posent `useUnsavedGuard`, dans la seconde PR. Un lien du menu vers le
  registre déjà ouvert (même chemin, `?nouveau=1` en moins) n'est pas un départ pour la garde, qui ne compare que le
  chemin (les onglets d'une fiche changent l'adresse par `?tab=`) : il referme encore le formulaire.
- **Fichiers** : `unsavedGuard.js`, `RecordActions.jsx`, `RecordList.jsx`, `SaisieGardee.test.jsx`, `frontend.md`.
- **Vérifié** : `frontend/src/core/components/SaisieGardee.test.jsx` (deux saisies dont l'une levée, boîte d'étape
  commencée : fond et Échap, création commencée : retour au registre ; témoins sans saisie) — trois rouges sur `main`
  b720287, cinq verts sur la branche.
- **Commit** : correction de #942, partie 1.
