# 2026-12-28 — #864 : le nom et l'emblème de Tafarina dans l'interface

<sub>[← Archives](../readme.md)</sub>

## L'interface porte le nouveau nom

- **Quoi** : « Tafarina » remplace « S-Aloha » dans les textes de l'interface, le titre de l'onglet, les noms des fichiers exportés et les exemples de saisie ; `BrandMark` dessine le nouvel emblème en deux encres (`--mark-wall`, `--mark-base`) ; favicon à plat ; logo du site ; la page de connexion explique le nom ; les repères de section sont des carrés ; le lien « Code source » mène au dépôt de l'organisation.
- **Pourquoi** : premier lot de l'ADR-0033 (#864).
- **Fichiers** : `frontend/src/` (35 fichiers), `frontend/public/favicon.svg`, `frontend/index.html`, `docs/assets/marque/`, `docs/assets/site/`, `mkdocs.yml`.
- **Documentation** : `frontend.md` (emblème, repères, page de connexion), `glossaire.md`, `produit.md`, `reporting.md`, `README.md`.
- **Limite** : les en-têtes HTTP, les clés du stockage du navigateur et le cookie gardent l'ancien nom ; ils changent dans un lot suivant, avec le serveur. La documentation et le README disent encore « S-Aloha » ailleurs : lot suivant.
- **Commit** : #864, nom et emblème.
