# 2026-12-12 — Test « C3 » de la console : attendre le défilement

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : le test « au retour d'une fiche, la console rouvre sur le groupe de l'adresse »
  attend le défilement (`waitFor`) au lieu de le lire juste après l'apparition du titre.
- **Pourquoi** : le défilement part d'un effet, qui s'exécute après l'affichage ; sur une
  machine chargée, le test lisait la liste avant lui. Il a échoué une fois en local le
  2026-12-11, puis en CI sur `main` à la fusion de la PR 606 (issue 607), sans lien avec le
  contenu de cette PR : le commit suivant de `main` est vert.
- **Le code de la console n'est pas touché** : le comportement est bon, seul le test lisait trop tôt.
