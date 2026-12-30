### Sécurité

- **Conteneurs** : `api`, `features` et `mcp` tournent sans droits root, sans capacité et en lecture seule sauf `/tmp` ; l'image de l'interface installe les versions verrouillées. Un fichier monté dans l'API doit être lisible de l'utilisateur 1654.
