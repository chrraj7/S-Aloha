### Corrigé

- **Import CSV des CI** : le contrôle lit une fois les noms déjà pris pour tout le fichier, et l'import enregistre les CI par lots de 500, au lieu de quatre à cinq requêtes par ligne. Un fichier de 2 000 lignes s'importe en quelques secondes au lieu d'environ une minute ; les refus et l'historique ne changent pas.
