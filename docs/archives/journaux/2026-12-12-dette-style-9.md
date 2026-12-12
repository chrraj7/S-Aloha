# 2026-12-12 — Dette de style, neuvième passe : projet, tri assisté, comparaison, modèles, liens, commentaires

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  1. `PartTable.jsx`, `TriageSuggestions.jsx`, `Comparison.jsx`, `StandardChanges.jsx`, `LinkedItems.jsx` et
     `Comments.jsx` (5 styles en ligne chacun) passent à des classes aux mêmes valeurs : l'évolution d'un
     score (couleur calculée) par `.delta.is-up` et `.delta.is-down`, un libellé de case en graisse normale par
     `label.inline-check.regular`, l'élément lié d'un autre périmètre par `.secondary.other-perimeter` ;
  2. `core/coherence.f15.test.js` : plafonds abaissés à 115 styles en ligne au total (112 mesurés) et 4 par
     fichier.
- **Vérification** : captures pleine page dans les deux thèmes sur une pile d'essai avant et après — tableaux
  de deux projets (phases, jalons, risques, étapes, formulaire d'ajout ouvert), comparaison de deux
  évaluations, modèles de changement standard et leur formulaire, liens d'un incident, d'un changement et
  d'un problème, commentaires d'un incident et d'une demande, suggestions du tri assisté sur un nouvel
  incident ; comparaisons identiques au pixel près ; attributs autres que `style` comparés, aucun perdu.
- **Pourquoi** : audit de design du 2026-12-11, lot 8 (A27), suite de #645.
