### Sécurité

- **Conteneur de l'interface** : nginx tourne sans privilège dans le compose, sans capacité,
  système de fichiers en lecture seule sauf `/tmp` ; le port 80 ne change pas.
