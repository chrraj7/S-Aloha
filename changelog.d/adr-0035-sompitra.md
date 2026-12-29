### Modifié

- **Pièces jointes** : `docker-compose.yml` fournit [Sompitra](https://github.com/tafarina-project/sompitra) à la place de Garage (profil `pieces-jointes`). Il se met en service avec une seule clé secrète. Tout autre stockage compatible S3 reste possible (ADR-0035).

### Mise à jour

- **Une installation qui se sert du Garage fourni** doit copier ses fichiers avant de changer de version : [exploitation, § Pièces jointes et courriels](docs/reference/exploitation.md#pièces-jointes-et-courriels). Celle qui a son propre stockage S3 n'a rien à faire.
