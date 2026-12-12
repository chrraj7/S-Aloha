# 2026-12-12 — Dette de style, troisième passe : fiche d'un CI, référentiel NIS 2

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  1. `ConfigurationItemDetail.jsx` (21 styles en ligne, il en reste un : le retrait calculé d'un CI
     selon sa distance dans la vue d'impact) et `ReferentialSettings.jsx` (20) passent à des classes
     aux mêmes valeurs : l'utilitaire `.para-gap` s'ajoute à ceux de la deuxième passe ; classes de
     composant pour les relations, l'impact et les attributs d'un CI (`.inline-pairs` pour les paires
     libellé : valeur sur une ligne) et pour la version, l'import et les objectifs du référentiel ;
     le curseur d'attente de l'import passe par `.file-pick.is-busy` ;
  2. `core/coherence.f15.test.js` : plafonds abaissés à 295 styles en ligne au total (293 mesurés)
     et 17 par fichier.
- **Vérification** : captures pleine page dans les deux thèmes sur une pile d'essai avant et après
  (10 vues : fiches de cinq CI, onglets Informations et Relations et impact, formulaire des
  attributs ; référentiel, objectif fermé et ouvert) ; les 20 comparaisons sont identiques au pixel
  près.
- **Pourquoi** : audit de design du 2026-12-11, lot 8 (A27), suite de #636.
- **Reste** : questionnaire (17), actif du sas (15), article (13), puis les autres ; tailles en pixels
  de `styles.css`.
