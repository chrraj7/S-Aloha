# 2027-01-02 — Recherche : une saisie sans accents trouve le texte accentué (#937, partie 1)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : la recherche plein texte passe de la configuration « french » à « french_unaccent » (copie de « french »,
  dictionnaire `unaccent` avant `french_stem` pour les mots à lettres non ASCII), des deux côtés de la comparaison :
  colonne générée `SearchVector` (`AppDbContext.cs`) et requête (`HybridSearch.TextConfig`). Migration additive
  `SearchUnaccent` : extension `unaccent`, configuration créée si elle manque, colonne générée et son index GIN
  recréés ; PostgreSQL recalcule la colonne, aucune donnée à migrer. `Down` rend « french » et retire la configuration.
- **Pourquoi** : #937 — « acces reseau » ne trouvait pas « accès réseau », « ete » ne trouvait pas « Été ». Option A
  de la [décision du mainteneur du 2027-01-02](https://github.com/tafarina-project/tafarina/issues/937#issuecomment-8306930586) :
  deux PR ; celle-ci porte la recherche. L'énoncé de RAG-05 (`recherche.md`) nomme la nouvelle configuration.
- **Reste** : le filtre `q` des registres, des connaissances et des CI par `EF.Functions.Unaccent` des deux côtés,
  dans la seconde PR ; d'ici là, les registres gardent les accents.
- **Fichiers** : `AppDbContext.cs`, `HybridSearch.cs`, la migration (trois fichiers), `SearchTests.cs`, `recherche.md`,
  `base-de-donnees.md`.
- **Vérifié** : `SearchTests.RAG_05_une_saisie_sans_accents_trouve_le_texte_accentue_par_les_mots` (« repeteur
  ephemere », « REPETEUR », « qx-ete » trouvent par les mots un article accentué) — rouge sur `main` b720287, vert sur
  la branche. Migration jouée sur une base PostgreSQL 16 (image `pgvector/pgvector:0.8.7-pg16` de `docker-compose.yml`)
  avec un passage déjà indexé : montée (colonne recalculée, index GIN recréé), descente, remontée.
- **Commit** : correction de #937, partie 1.
