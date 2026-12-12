# 2026-12-12 — Cartographie : lisible à l'ouverture

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  1. la carte ne s'ajuste plus à la fenêtre quoi qu'il en coûte : son échelle d'ouverture a un
     plancher (0,6), elle se parcourt en la faisant glisser ; deux boutons dans son coin,
     « Tout voir » (l'ajustement d'avant) et « Vue lisible » ;
  2. à 640 px et moins, la vue en tableau s'ouvre par défaut, la carte reste à un clic ;
  3. le signe d'un écart de continuité sur un nœud est dessiné (pastille « ! »), plus un
     caractère dont le dessin dépend du système ;
  4. chaque brique porte l'icône de son type, dans la grammaire du jeu d'icônes (service,
     application, serveur, base de données, données, réseau, stockage, poste de travail,
     logiciel, « Autre » à défaut), teintée selon l'élément (CI, service, hors service) ; le
     type reste écrit (demande du mainteneur après l'avoir vue sur une pile d'essai).
- **Pourquoi** : audit de design du 2026-12-11, lot 10 (A41, fin d'A19), sur décision du
  mainteneur du 2026-12-12 (#591). À 1 440 px, un nœud de 210 px était rendu à environ 80 px, son
  texte à moins de 5 px ; à 390 px, la carte était un trait.
- **Non changé** : les trois tiers, le tracé des arêtes, la simulation de panne, l'échelle
  minimale que l'utilisateur peut atteindre à la molette (0,1).
