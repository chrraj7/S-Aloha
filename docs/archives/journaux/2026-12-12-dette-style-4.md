# 2026-12-12 — Dette de style, quatrième passe : questionnaire, fiche d'un article

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  1. `Questionnaire.jsx` (17 styles en ligne) et `ArticleDetail.jsx` (13) passent à des classes aux
     mêmes valeurs : utilitaires `.flush` et `.field-grow` ; classes de composant pour les exigences,
     réponses et preuves du questionnaire et pour la lecture, les versions et le cycle d'un article ;
  2. `Notice` accepte `className`, ajoutée à sa classe (la marge d'une erreur d'exigence) ;
  3. `core/coherence.f15.test.js` : plafonds abaissés à 265 styles en ligne au total (263 mesurés)
     et 15 par fichier.
- **Vérification** : captures pleine page dans les deux thèmes sur une pile d'essai avant et après —
  questionnaires de trois évaluations entièrement dépliés (jusqu'à 36 520 px de haut : la fenêtre
  prend la hauteur de la zone qui défile), fiches et lecture de quatre articles ; les 16 comparaisons
  sont identiques au pixel près. Non visibles faute de données dans la démonstration : preuves
  d'une exigence, texte importé d'une exigence, versions publiées d'un article, article soumis,
  messages d'erreur ; leurs classes reprennent les valeurs à l'identique.
- **Pas fait** : la fiche d'un actif du sas (15), faute d'actif dans la démonstration pour la
  comparer ; la base de l'AMD n'est pas modifiée pour en créer.
- **Pourquoi** : audit de design du 2026-12-11, lot 8 (A27), suite de #638.
