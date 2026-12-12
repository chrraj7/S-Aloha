# 2026-12-12 — Site de documentation : menu allégé, boutons de l'accueil, cache du style

<sub>[← Archives](../readme.md)</sub>

Suite de la remise en état du site (PR 622), après relecture du mainteneur sur un aperçu.

- **Menu** : les onglets « Décisions » et « Projet » sont retirés (choix du mainteneur).
  Restent Accueil, Découvrir, Pratiques ITIL, Installer et administrer, Technique. Les
  décisions, le plan d'action et la page de soutien restent publiés : l'index de l'accueil
  y mène.
- **Boutons de l'accueil** : « Installer », « Découvrir le produit » et « Code source »
  passaient à la ligne à côté de la capture, notamment à 1024 px de large. Ils tiennent
  sur une ligne : boutons resserrés, sans retour à la ligne, colonnes égales jusqu'à
  1220 px ; ils ne se replient que sous 960 px, quand la vitrine passe en une colonne.
- **Cache** : la feuille de style du site est appelée avec l'empreinte de son contenu
  (`site.css?v=…`, posée par `scripts/mkdocs-accueil.py`), pour qu'un navigateur ne garde
  pas l'ancienne après une publication.
- **Vérifié sur le nœud d'essai** : construction sans erreur, 69 pages, 6 662 liens
  internes et ancres contrôlés, aucun mort ; boutons relus à 965, 1024, 1280, 1920 et
  2560 px de large.
