# 2026-12-11 — Reporting : onglets sans défilement, en-tête resserré

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : sur la page du reporting,
  1. la barre d'onglets ne défile plus : « Synthèse », « Conformité », « Configuration » et
     « Assisté » à l'écran (nom complet gardé pour le panneau, l'impression et les lecteurs
     d'écran), passage à la ligne sous la largeur des huit onglets ;
  2. période, service, périmètre et exports rejoignent la ligne du titre (la carte des filtres
     disparaît) ; sur téléphone, les filtres sont sur deux colonnes ;
  3. une barre horizontale à zéro n'est plus dessinée, son chiffre est en retrait (répartitions,
     entonnoir des problèmes) ;
  4. sous 1 024 px, les cartes de la grille ne dépassent plus de l'écran (`minmax(0, 1fr)`).
  Dans `Tabs.jsx`, pour toutes les autres barres : le bord où il reste des onglets s'estompe et
  l'onglet choisi est ramené dans la barre.
- **Pourquoi** : à 1 440 px, le huitième onglet était hors de l'écran (1 272 px d'onglets pour
  1 080 px de place), trois à 1 024 px, six sur téléphone, sans autre indice qu'une barre de
  défilement ; le mainteneur a désigné cette barre comme le premier défaut de la page. Les
  filtres occupaient une carte entière au-dessus des onglets ; une barre de 4 px se lisait comme
  une valeur ; à 390 px, les cartes de graphiques débordaient de 10 px.
- **Vérifié** : mesure des débordements sur les huit onglets à 1 440, 1 024 et 390 px sur le
  laboratoire (aucun onglet hors écran, aucune carte débordante) ; tests de l'interface.
- **Reste** : les tableaux larges défilent encore dans leur carte sur téléphone.
