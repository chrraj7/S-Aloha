# 2026-12-28 — #864 : la documentation porte le nom de Tafarina

<sub>[← Archives](../readme.md)</sub>

## Le nom et les adresses dans la documentation

- **Quoi** : « Tafarina » remplace « S-Aloha » dans le README, la documentation de référence, le plan d'action, le guide de contribution et le site ; les liens vont vers `tafarina-project/tafarina`, `tafarina-project/tafarina-mobile` et `tafarina-project.github.io/tafarina` ; le README montre l'emblème, en version claire ou sombre selon le thème du lecteur.
- **Pourquoi** : deuxième lot de l'ADR-0033 (#864).
- **Fichiers** : `README.md`, `CONTRIBUTING.md`, `SECURITY.md`, `mkdocs.yml`, `docs/` hors archives et décisions (30 fichiers).
- **Documentation** : ce lot est la documentation.
- **Limite** : les identifiants encore en service gardent leur nom dans les pages qui les décrivent (en-têtes `X-S-Aloha`, images `ghcr.io/chrraj7/s-aloha-*`, base, variables, dossiers de l'agent) ; ils changent avec le code, dans les lots suivants. La section sur la mise à jour d'une installation antérieure au 2026-10-06 n'est pas touchée. Les captures d'écran montrent encore l'ancien nom.
- **Commit** : #864, documentation.
