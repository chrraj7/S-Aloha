# 2026-12-22 — Continuité : mise en page des priorités, des tableaux en 1 024 px, de la carte « Étapes faites » (#801)

- **Quoi** : les six défauts mineurs relevés le 2026-12-22 sur les pages de la continuité (F20), sans changement de règle.
  1. Capacité de reconstruction, « Priorités » : les filtres Criticité et Niveau côte à côte (`.card-head .toolbar select`
     à sa largeur) ; la colonne Service garde 11rem quand le tableau a la place (`table.capacity-priorities`).
  2. La matrice par criticité et par niveau (`table.matrix`) : colonnes de chiffres resserrées, dans la plus large des
     deux colonnes (`report-grid split`).
  3. Préparation : le responsable et l'échéance de revue passent sous le thème (`fold`) quand le cadre est étroit.
  4. Carte « Étapes faites » : espaces insécables dans chaque vague, la ligne ne se coupe qu'entre deux vagues.
  5. Conduite : une reprise projetée un autre jour que la lecture (`table.now` de l'API) porte sa date.
  6. Dossier hors ligne à imprimer : les durées par `hours` (« 1 h »), comme le plan d'exécution et le rapport.
- **Pourquoi** : relecture dans un navigateur de `main` `999230f6` (#801), points 1 à 4 cités « Restent, mineurs » au
  journal `2026-12-22-f20-9.md`, points 5 et 6 ajoutés en commentaire de l'issue.
- **Vérifié** : Chromium, API simulée, 1 440 et 1 024 px. En 1 024 px, la matrice passe de 389 px pour un cadre de 286 à
  340 pour 340, le tableau de la préparation de 839 pour 664 à 664 pour 664 ; en 1 440 px, les deux filtres sont sur la
  même ligne (176 et 184 px) et la colonne Service passe de 122 à 176 px. Tests `ReconstructionCapacity`, `ExerciseConduct`
  et `OfflineKit` « #801 », rouges sur `main`, verts après. Reste : en 1 024 px, le tableau des priorités défile encore
  dans sa carte (698 px pour 626), comme avant ; non relevé par l'issue.
- **Commit** : correction de #801.
