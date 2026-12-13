# 2026-12-13 — Site : l'édition anglaise sous /en/

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `pages.yml` construit les deux éditions sur un même site : l'édition française (`main`) à la racine,
  l'édition anglaise, tirée de `pub/en`, sous `/en/`. L'environnement de déploiement n'accepte que `main` : une
  poussée sur `pub/en` lance un job qui demande à `main` de reconstruire (`gh workflow run`, permis au jeton du
  workflow). Un échec de la construction anglaise se voit sur l'exécution sans bloquer le site français.
  `mkdocs.yml` gagne un sélecteur de langue (`extra.alternate`).
- **Pourquoi** : décision du mainteneur du 2026-12-13 pour l'édition anglaise (site sous `/en/`). Le même
  `pages.yml` est porté sur `pub/en` par sa propre PR (#692).
- **Non vérifié ici** : la construction du site (pas de `mkdocs` sur le poste, nœud d'essai injoignable) ; la
  première exécution sur `main` en fait la preuve.
