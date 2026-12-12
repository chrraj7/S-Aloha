# 2026-12-12 — Console : le test du constat C3 attend le défilement

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : le test « C3 : au retour d'une fiche, la console rouvre sur le groupe de l'adresse » attend que le
  défilement vers le groupe ait eu lieu (`waitFor`) au lieu de le lire aussitôt après l'affichage du titre.
- **Pourquoi** : le défilement part d'un effet, exécuté après l'affichage ; sous charge, le test lisait la liste
  avant lui et échouait (« expected [] to deeply equal [ 'decisions' ] »), ce qui a rougi `main` le 2026-12-12 (#607)
  sans qu'aucun code soit en cause.
- **Test** : `npx vitest run src/core/pages/Console.constats.test.jsx` rejoué 25 fois de suite : 25 verts.
- **Documentation** : aucune, le comportement de l'application ne change pas.
- **Commit** : #607, test du constat C3
