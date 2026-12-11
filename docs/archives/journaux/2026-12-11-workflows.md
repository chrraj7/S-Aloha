# 2026-12-11 — Workflows revus : wiki retiré, tags de publication, Dependabot, durée de la CI

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : quatre points d'une revue des workflows.
  1. **Wiki retiré** : le mainteneur a désactivé le wiki ; `wiki.yml` et `scripts/sync-wiki.py`
     sont supprimés, le protocole documentaire (§ 6) et la page « Soutenir » (contrepartie Bronze)
     suivent.
  2. **Tags de publication restreints** : `publication.yml` ne part que sur un tag `vX.Y.Z` en
     chiffres (ni suffixe, ni préversion, ni zéro en tête) poussé par le mainteneur, et ne pose
     `latest` que sur la plus haute version ; `agent.yml` ne joint ses archives qu'à une release du
     mainteneur sur un tag de version. Une règle du dépôt réserve la création des tags `v*` aux
     administrateurs.
  3. **Fusion Dependabot explicite** : les conditions sont écrites en tête de `dependabot.yml` ; le
     type de chaque dépendance est lu dans les métadonnées des commits de Dependabot
     (`update-type`), plus dans une expression sur la description ; refus, type absent ou inconnu
     laissent la PR à la main ; un tableau de la décision va dans le résumé de l'exécution.
  4. **CI plus courte, après mesure** (20 exécutions réussies de la CI, 8 de CodeQL) : durée murale
     médiane de 5 min ; chemin critique : l'étape « Tests » de l'API (196 s, dont 38 s de
     restauration et de construction) et « Analyze (csharp) » de CodeQL (4,3 min, dont 156 s de
     construction). CodeQL construit les trois projets de tests en une fois, par une solution
     écrite dans le job (95 s → 80 s en local), sans les analyseurs Roslyn, qu'il n'utilise pas
     et que le job API fait tourner (74 s → 64 s en local). Essayé puis retiré : télécharger l'image
     PostgreSQL des tests en arrière-plan ; l'attente avant les tests (≈ 50 s) n'en vient pas,
     et la décompression ralentit la construction (61 s au lieu de 38 s). Aucun contrôle retiré
     ni allégé.
- **Pourquoi** : le wiki n'existe plus ; un compte autre que le mainteneur pouvait publier des
  images, et une corrective d'une ancienne série aurait fait reculer `latest` ; une expression sur
  la description lisait la version sans le type que Dependabot donne lui-même ; les attentes de
  CI sont longues.
- **Vérifié** : la nouvelle lecture Dependabot rejouée sur #511 à #514 (fusion acceptée), et sur
  une version majeure et un commit d'un autre auteur simulés (refusés) ; actionlint et zizmor ; les
  durées se relisent sur la CI de la PR.
- **Documentation** : `docs/protocole-documentation.md` (§ 6), `docs/readme.md`,
  `docs/reference/architecture.md`, `docs/reference/exploitation.md`,
  `docs/reference/securite.md`, `docs/soutenir.md`
- **Commit** : Workflows revus
