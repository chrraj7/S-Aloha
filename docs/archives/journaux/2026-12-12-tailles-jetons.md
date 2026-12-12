# 2026-12-12 — Tailles de texte : les valeurs de l'échelle passent par leur jeton

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  1. dans `styles.css`, 27 `font-size` en px qui valaient un jeton (12 px ×9, 11,5 ×7, 13 ×6, 16 ×2, 15 ×2,
     28 ×1) s'écrivent par lui (`var(--fs-xs)`…), `html` compris ;
  2. `core/coherence.f15.test.js` refuse une taille en px qui vaut un jeton, et plafonne à 39 les tailles hors
     de l'échelle.
- **Vérification** : les jetons ne sont définis qu'une fois, sur `:root`, et nulle part redéfinis : le rendu
  est identique par construction. Captures pleine page de quatre pages (console, reporting, fiche d'un
  projet, registre des incidents) dans les deux thèmes sur une pile d'essai, avant et après : identiques au
  pixel près.
- **Reste** : 39 tailles hors de l'échelle (14 px ×12, 11 ×7, 12,5 ×5, 10,5 ×3, chiffres et graphiques de 9 à
  40 px), dont le sort se décide écran par écran.
- **Pourquoi** : audit de design du 2026-12-11, lot 8 (A27), décision du mainteneur du 2026-12-12.
