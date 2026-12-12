# 2026-12-12 — Environnement de développement (Codespaces, Dev Containers)

<sub>[← Archives](../readme.md)</sub>

- **Constat** : une préconstruction Codespaces était réglée sur le dépôt depuis le matin,
  à chaque push sur `main` et dans deux régions, alors que le dépôt n'avait aucun
  `devcontainer.json`. Elle préconstruisait donc l'image générique par défaut, sans les
  outils ni les dépendances du projet : onze passes d'environ vingt-deux minutes dans la
  journée, pour un environnement où `dotnet test` ne tournait pas (pas de .NET 11).
- **Ajout** : `.devcontainer/devcontainer.json`, aux versions de la CI (.NET 11, Node 26,
  Python 3) avec Docker pour le mode démonstration et les tests d'API. Les dépendances
  (`dotnet restore` des trois projets de tests, `npm ci` de l'interface) sont restaurées
  à la préconstruction ; les ports 80 (mode démonstration) et 5173 (vite) sont relayés.
- **Reste au mainteneur** (réglage du dépôt, hors du code) : ne déclencher la
  préconstruction qu'au changement de configuration, ou la planifier, plutôt qu'à chaque push.
- **Non vérifié ici** : la configuration n'a pas pu être construite avant fusion (pas de
  Docker sur le nœud d'essai) ; la première préconstruction après fusion en fait la preuve.
- `CONTRIBUTING.md` signale l'environnement.
