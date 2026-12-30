# 2026-12-30 — Images de conteneur sans privilège, dépendances verrouillées

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : l'API, le conteneur des fonctionnalités et le serveur MCP tournent sous l'utilisateur sans privilège de leur image,
  sans capacité, système de fichiers en lecture seule sauf `/tmp`. L'image de l'interface s'installe avec `npm ci`, aux
  versions du fichier de verrouillage que la CI contrôle.
- **Pourquoi** : moindre privilège, et une image faite des dépendances contrôlées.
- **Fichiers** : `backend/Dockerfile` (dont `ping`, que .NET appelle sans droits root pour le balayage, CFG-46), `docker-compose.yml`,
  `frontend/Dockerfile`, `frontend/.dockerignore`, `ComposeSecretsTests.cs`.
- **Documentation** : durcissement dans `securite.md` ; fichier d'autorité de l'annuaire lisible de l'utilisateur 1654 dans `exploitation.md`.
- **Vérifié** : un test dans `ComposeSecretsTests.cs` ; images construites et démarrées avec ces réglages sous podman : migrations
  jouées, `/health/ready` et `/health` à 200, écriture refusée hors de `/tmp`, `ping` sans capacité. Non essayé sous Docker.
- **Commit** : images de conteneur sans privilège, dépendances de l'interface verrouillées.
