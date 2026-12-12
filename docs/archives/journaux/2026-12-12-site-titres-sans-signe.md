# 2026-12-12 — Site de documentation : plus de signe « ¶ » à côté des titres

<sub>[← Archives](../readme.md)</sub>

- **Constat** (mainteneur) : un signe « ¶ » s'affichait à côté des titres de section du
  site, au survol et sur la section visée par l'adresse (`…#conséquences`).
- **Cause** : le lien permanent des titres (`toc.permalink`), activé avec la remise en
  état du site.
- **Correction** : `permalink: false` dans `mkdocs.yml`. Les ancres des titres ne changent
  pas : les liens vers une section restent valides, et le sommaire de la page les donne.
- **Vérifié sur le nœud d'essai** : construction sans erreur, 69 pages, liens internes et
  ancres contrôlés, aucun mort ; plus aucun lien permanent dans les pages construites.
