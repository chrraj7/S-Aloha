# 2026-12-12 — Registres : colonnes secondaires repliées sous le titre

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `DataTable` accepte des colonnes `fold`. Quand le cadre du tableau fait 860 px ou
  moins, elles quittent les colonnes et se lisent sous le titre de la ligne, en ligne grise ; la
  place rendue va au titre. Les douze registres déclarent leurs colonnes secondaires.
- **Pourquoi** : audit de design du 2026-12-11 (A2). À 1 024 px avec le panneau ouvert, il reste
  664 px au tableau ; huit registres sur douze en demandaient plus (682 à 845 px) et, sur cinq,
  la colonne Statut sortait de l'écran.
- **Décision du mainteneur** (issue 591) : replier, plutôt que masquer, passer en cartes dès
  1 024 px ou laisser défiler ; restent en colonnes ce qui dit l'urgence, se replient ce qui dit
  qui et quoi.
- **Mesuré sur le laboratoire** à 1 024 px, sur les douze registres : avant, 8 tableaux plus
  larges que leur cadre, 5 statuts hors écran ; après, aucun débordement, statut visible partout.
  À 1 440 px, colonnes inchangées ; à 390 px, carte inchangée.
