# 2026-12-12 — Tailles de texte : toutes sur l'échelle

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : les 39 `font-size` en px qui restaient dans `styles.css`, et celle de `map.css`, vont au jeton le plus
  proche : 14 px → 15 (`--fs-base` : cellules, champs, boutons, onglets, liens du menu, ×12) ; 9 à 11 px → 11,5
  (badges, surtitres, graduations des graphiques, ×15) ; 12,5 px → 12 (×5) ; 18 px → 20 (marque du menu) ; 24 px → 28
  (marque de la page de connexion, gardée au-dessus de celle du menu) ; 26 et 30 px → 28 (titre de page et chiffres
  des tuiles sur téléphone, chiffre de l'anneau du score ; le bloc téléphone déclarait deux fois le titre, à 26 puis
  30 px, et seul le second s'appliquait ; le premier est retiré) ; 34 et 40 px → 32 (chiffres des indicateurs et des tuiles). `core/coherence.f15.test.js` refuse
  désormais tout `font-size` en px dans les feuilles de style.
- **Vérification** : captures pleine page avant et après sur une pile d'essai, deux thèmes : connexion, console,
  registre et fiche d'un incident, reporting (synthèse, incidents, changements), burndown et tableau de projets,
  synthèse d'une évaluation, configuration, cartographie, analyses de cause racine, portefeuille, et trois écrans à
  390 px. Revue des zones sensibles : badges du menu, tuiles, anneau du score, graduations, échelle du Gantt.
- **Pourquoi** : audit de design du 2026-12-11, lot 8 (A27). Le mainteneur a vu les planches des deux variantes
  (14 px → 13 ou → 15) puis retenu la recommandation, variante B (#591, 2026-12-12).
