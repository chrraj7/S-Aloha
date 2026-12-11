# 2026-12-11 — Projets : page « Portefeuille »

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : une page `/projects/portfolio`, seconde sous-entrée de l'espace Projets après le
  registre (PRJ-35). Quatre chiffres (projets en cours ou suspendus, avancement moyen, projets
  hors tolérance avec le détail délai et coût, risques ouverts dont les critiques), le tableau
  d'avancement rangé par urgence (hors tolérance, à surveiller, le reste), les projets par
  méthode et la matrice des risques. Le tableau et la matrice sont ceux de l'onglet
  « Changements & projets » du reporting, sortis en composants partagés ; dans le portefeuille,
  les tolérances suivent le nom du projet pour rester lisibles sur un écran étroit.
- **Pourquoi** : demande du mainteneur. L'espace Projets ne contenait que la liste des projets,
  et l'état du portefeuille ne se lisait que dans un onglet du reporting, mêlé aux changements.
- **Choix** : la page lit l'API existante du reporting (`changes-projects`), sans nouveau
  calcul : mêmes chiffres aux deux endroits. La requête calcule aussi les changements de la
  période, inutiles ici ; un point d'accès propre viendra avec la volumétrie par statut, encore
  à faire.
- **Vérifié** : sur le laboratoire à 1 440, 1 024 et 390 px (aucun débordement de page) ; tests
  de la page et du menu.
