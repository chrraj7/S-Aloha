# 2026-12-28 — #866 : les images de `main` et les workflows après le passage à l'organisation

<sub>[← Archives](../readme.md)</sub>

## Publier de nouveau depuis l'organisation

- **Quoi** : `scripts/publier-images.sh` publie sous `ghcr.io/tafarina-project/tafarina-*` ; quatre workflows nomment le mainteneur au lieu de comparer l'acteur au propriétaire du dépôt ; les liens de signalement privé et la commande de vérification de provenance donnent la nouvelle adresse.
- **Pourquoi** : le dépôt appartient à l'organisation `tafarina-project` depuis le 2026-12-28. Son jeton ne peut plus écrire dans les paquets de l'ancien compte : « Images edge » échouait et `main` était rouge (#866). Le propriétaire étant une organisation, la condition « acteur = propriétaire » n'était plus jamais vraie : une version publiée n'aurait poussé ni image ni archive de l'agent, et « Fusion d'office » comme « Commentaires » ne partaient plus.
- **Fichiers** : `scripts/publier-images.sh`, `.github/workflows/agent.yml`, `commentaires.yml`, `fusion-office.yml`, `publication.yml`, `.github/ISSUE_TEMPLATE/bug.yml`, `config.yml`.
- **Documentation** : `exploitation.md` (images `edge`), `README.md` (suivre `main`), note `changelog.d/866.md`.
- **Limite** : le compose lit encore les anciens noms d'images. `latest` et `v1.3.0` y restent disponibles ; `edge` y est figé. Les nouveaux noms entrent dans le compose avec la version 2.0.0 (ADR-0033).
- **Commit** : #866.
