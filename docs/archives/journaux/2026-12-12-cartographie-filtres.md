# 2026-12-12 — Cartographie : filtres repliés sur téléphone

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : à 640 px et moins, la barre des filtres de la cartographie (périmètre, environnement,
  tier, type, criticité, service) est fermée par défaut, sous un bouton « Filtres » qui donne le
  nombre de filtres réglés (« Filtres (2) ») et devient « Masquer les filtres » une fois ouvert
  (`aria-expanded`, `aria-controls`). Au-delà de 640 px, le bouton n'est pas affiché et la barre
  reste ouverte, comme avant.
- **Pourquoi** : audit de design du 2026-12-11, lot 10 (A41), dernier point du lot après #625 : à
  390 px, les six listes, une par ligne, repoussaient la carte et le tableau sous le pli.
- **Écart avec l'audit** : la maquette écrivait « Filtres (5) », le nombre de listes ; le bouton
  donne le nombre de filtres réglés, la seule information utile une fois la barre repliée.
- **Non changé** : les filtres eux-mêmes, leur ordre, leur reprise dans l'adresse ; la carte d'un
  CI (`?ci=`), qui n'a que la profondeur.
