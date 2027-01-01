# 2027-01-01 — Import CSV des CI : plafond de taille du corps (CFG-30)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  - `backend/Modules/ServiceConfigurationManagement/Controllers/ConfigurationItemsController.cs` : `POST /api/configuration-items/import` porte `[RequestSizeLimit(MaxImportBytes)]` et `[DeclaredBodyLimit(MaxImportBytes)]`, 5 Mo.
  - `backend/Core/Platform/DeclaredBodyLimit.cs` : filtre de ressource qui répond 413 quand la longueur annoncée dépasse le plafond, avant la liaison du DTO.
  - `tests/Tafarina.Api.Tests/ConfigurationLot3Tests.cs` : `CFG_30_un_import_de_plus_de_5_Mo_est_refuse_avant_d_etre_lu`.
  - Documentation : CFG-30 et sa route (`gestion-de-la-configuration.md`), § Taille des imports (`exploitation.md`).
- **Pourquoi** : le corps entier était désérialisé avant le contrôle des 5 000 lignes, jusqu'aux 16 Mo de nginx ou aux 30 Mo de Kestrel en accès direct. `[RequestSizeLimit]` seul n'agit pas sous le serveur de test, qui n'a pas la fonction de plafond : d'où le filtre sur la longueur annoncée, que le navigateur envoie toujours.
- **Vérifié** : test rouge sur `main` (400 au lieu de 413), vert sur la branche ; suite d'API, `dotnet format whitespace`, `scripts/check-docs.py`, `scripts/check-hygiene.py`.
- **Commit** : plafond de taille de l'import CSV des CI (CFG-30).
