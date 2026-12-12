# 2026-12-12 — Projets : vues prédéfinies dans le menu

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : le module Projets de `modules/registry.js` reçoit trois sous-entrées entre le
  registre et le portefeuille : « Mes projets » (`/projects?mine=1`, les projets que je pilote),
  « En cadrage » (`?status=Cadrage`) et « En cours » (`?status=En cours`). Elles ouvrent le
  registre commun, déjà filtrable par l'adresse ; la sous-entrée active suit l'adresse, un autre
  statut reste au registre.
- **Pourquoi** : audit de design du 2026-12-11, lot 9 (A57, demande du mainteneur), option A,
  retenue avec l'option B (le portefeuille, #577). L'espace Projets n'avait que deux entrées ;
  les vues prédéfinies sont celles qu'offrent déjà les incidents.
- **Écart avec l'audit** : « À valider » y désignait les projets en cadrage ; l'entrée porte le
  nom du statut, « En cadrage », pour que le titre de la page et le filtre disent la même chose.
- **Non retenu ici** : « Hors tolérance », calculée et non filtrable ; l'option C (un point
  d'accès propre au portefeuille, volumétrie par statut et par méthode) reste à décider.
- **Non changé** : l'API, le registre, le portefeuille.
