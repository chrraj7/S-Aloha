### Sécurité

- **Pièces jointes** : `docker-compose.yml` fournit [Sompitra 0.1.2](https://github.com/tafarina-project/sompitra/releases/tag/v0.1.2). Des clients muets ou lents ne bloquent plus le stockage, une demande qu'il ne sait pas honorer est refusée au lieu d'être mal servie, et les fichiers déposés sont réservés au compte du service et à root (SOC-25).

### Mise à jour

- **Profil `pieces-jointes`** : `docker compose --profile pieces-jointes up -d sompitra` après avoir pris le nouveau `docker-compose.yml` ; même volume, mêmes réglages. Une sauvegarde du volume lancée avec un autre compte que root ou 10001 ne lit plus les nouveaux fichiers.
