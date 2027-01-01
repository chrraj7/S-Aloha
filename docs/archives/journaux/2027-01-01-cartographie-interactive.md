# 2027-01-01 — Cartographie : panneau de détail, analyses et réglages d'affichage (F19, CAR-10 à CAR-14)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  - panneau de détail au clic ou à Entrée, chaîne isolée, plusieurs pannes à la fois avec leur distance, chemin entre deux éléments, composants critiques, orientation, tiers et hôtes repliables, plein écran, export SVG ;
  - les analyses portent toujours sur la carte entière ; les réglages d'affichage ne changent que le dessin. Une première version calculait la panne sur la carte réglée : replier un tier faisait disparaître des services touchés du résultat ;
  - l'export SVG s'écrit depuis les positions calculées (`exportSvg.js`), et non depuis l'écran, qui ne contient que les éléments visibles ;
  - un élément se déplace bien, à la souris et aux flèches : la carte n'écoutait pas les changements de React Flow.
- **Pourquoi** : la carte se consultait, mais ne servait pas à analyser une panne. Les composants critiques viennent de l'API (CAR-14) : la redondance n'étant pas modélisée (ADR-0031), la carte ne parle pas de point unique de défaillance.
- **Fichiers** : `frontend/src/modules/service-configuration-management/map/` (`CmdbFlow.jsx`, `CmdbMapPanel.jsx`, `layout.js`, `exportSvg.js`, `map.css`), `frontend/src/styles.css`.
- **Documentation** : `cartographie-et-resilience.md` (CAR-10, CAR-12, CAR-14), `frontend.md`.
- **Vérifié** : suite de l'interface, et essais dans Chromium sur des cartes de 6, 150 et 500 éléments, en thème clair et sombre et à la largeur d'un téléphone.
- **Commit** : cartographie interactive (F19, CAR-10 à CAR-14)
