# 2027-01-02 — Registres : le filtre `q` ignore les accents (#937, partie 2)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : le filtre `q` des registres (`RecordController.Search`), de la base de connaissances (titre, mots-clés,
  contenu, `KnowledgeController`) et des CI (nom, `ConfigurationItemsController`) compare par
  `EF.Functions.Unaccent` des deux côtés : la colonne et la saisie. L'extension `unaccent` vient de la migration
  `SearchUnaccent` (partie 1, #1073) ; aucune migration ici. Les identifiants (référence, code applicatif, numéro de
  série, adresse IP) restent comparés tels quels, en minuscules.
- **Pourquoi** : #937 — « acces reseau » ne trouvait rien au registre. Option A de la
  [décision du mainteneur du 2027-01-02](https://github.com/tafarina-project/tafarina/issues/937#issuecomment-8306930586),
  seconde PR. Les énoncés de SOC-11, PRB-09 et CHG-10 ne changent pas : la précision est dans leur cellule de statut.
- **Fichiers** : `RecordController.cs`, `KnowledgeController.cs`, `ConfigurationItemsController.cs`, `SearchTests.cs`,
  `regles-metier.md`, `gestion-des-problemes.md`, `habilitation-des-changements.md`.
- **Vérifié** : `SearchTests.SOC_11_le_filtre_q_des_registres_des_connaissances_et_des_CI_ignore_les_accents`
  (problème, article par son titre et par son contenu, CI ; témoin d'un mot absent) — rouge sur `main` 782032a, vert
  sur la branche.
- **Commit** : correction de #937, partie 2.
