# 2026-12-11 — Interface sur écran étroit : la page ne défile plus de côté

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : seconde passe de la revue du produit, sur une pile `main` de démonstration : 51 pages,
  fiches et formulaires de création ouverts à 390 px (téléphone) et à 820 px (tablette) de large.
  Aucune erreur JavaScript, les neuf formulaires de création s'ouvrent. Quatre défauts à 390 px,
  corrigés dans la feuille de style :
  - la **console** défilait de côté de 212 px : le `.sr-only` de l'en-tête « Détail » du tableau des
    Relances, positionné, s'accrochait à `.main` (cadre depuis le constat C9) au bout du tableau ; un
    cadre qui défile en largeur est désormais `position: relative` ;
  - le **menu « Plus »** d'une fiche, ouvert à partir de son bouton avec 220 px de large, sortait de
    l'écran par la droite (32 à 106 px selon la fiche) : il s'ouvre sur la largeur de la barre d'actions ;
  - l'**en-tête de l'import CSV** des CI, un code en ligne insécable, poussait la page de 70 px : il
    se coupe ;
  - la grille **« À suivre »** de la console imposait 380 px à sa colonne : `min(380px, 100%)`.
- **Faux positifs écartés** : tableaux et barres d'onglets plus larges que l'écran défilent dans leur
  cadre, comme prévu.
- **Vérifié** : interface reconstruite et rejouée sur la même pile, 102 mesures, plus aucune page qui
  défile de côté ; menu et import relus sur capture ; trois tests de la feuille de style ajoutés ;
  suite de l'interface au vert.
- **Documentation** : `docs/reference/frontend.md` (§ Responsive)
- **Commit** : Interface sur écran étroit
