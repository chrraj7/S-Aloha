# 2026-12-12 — Filtres : un libellé visible par champ

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `core/components/FilterField.jsx` pose un champ de filtre sous son libellé ; les
  barres des pages Utilisateurs, Journal d'audit, Inventaire, Cartographie et de l'historique
  d'une fiche l'emploient, dans la barre des registres (`.registry-toolbar`). Le filtre « Type »
  du journal d'audit s'appelle « Pratique », comme ses valeurs ; celui de l'inventaire dit ce
  qu'il filtre selon l'onglet (« Gouvernance et criticité », « Support et garantie »).
- **Pourquoi** : audit de design du 2026-12-11, lot 6 (A21). Ces barres n'avaient que des textes
  d'invite : une liste réglée sur « Production » ne disait plus qu'elle filtrait
  l'environnement, et la cartographie empilait cinq listes sans titre sur téléphone.
- **Reste du lot 6** : l'ordre d'un registre à écrire et le tri par en-tête (A25).
