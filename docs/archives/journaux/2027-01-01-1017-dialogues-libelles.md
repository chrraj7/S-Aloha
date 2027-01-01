# 2027-01-01 — Interface : champs des relations de CI nommés, Échap retenu pendant une suppression (#1017)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `ConfigurationItemDetail.jsx` nomme les deux champs d'ajout d'une relation (`aria-label` « Type de
  relation » et « Référence du CI cible »). `DeleteDialog.jsx` ne se ferme plus par Échap pendant que la suppression
  court : l'écouteur, posé une fois, lit l'état par une référence, comme le clic sur le fond lisait déjà `busy`. Ses
  identifiants de titre et de texte viennent de `useId()`, comme ceux de `ConfirmDialog`.
- **Pourquoi** : #1017 (revue d'accessibilité) — champs sans nom accessible ; Échap fermait la boîte pendant une
  suppression en cours ; `delete-title` et `delete-body` figés se répétaient si deux boîtes étaient rendues ensemble.
- **Fichiers** : `DeleteDialog.jsx`, `ConfigurationItemDetail.jsx`, leurs tests.
- **Documentation** : `frontend.md`, ligne de la suppression.
- **Vérifié** : `DeleteDialog.test.jsx` — pendant la suppression, ni Échap ni le clic sur le fond ne ferment ; deux
  boîtes ont des identifiants distincts et chacune est nommée par son titre. `ConfigurationItemDetail.per08.test.jsx`
  — les deux champs se trouvent par leur nom. Rouges sur `main` f0e7f35, verts avec le changement. Suite de
  l'interface : 790 tests verts ; `vite build` sans erreur.
- **Commit** : correction de #1017.
