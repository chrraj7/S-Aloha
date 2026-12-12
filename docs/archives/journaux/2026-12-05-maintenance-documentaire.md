# 2026-12-05 — Maintenance documentaire après F15

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : passe de la routine documentaire sur les fusions du 2026-11-27 au 2026-12-01
  (#436 à #483 : navigation en espaces, chantier F15, mises à jour de dépendances). La référence
  est réalignée sur le code là où les PR ne l'avaient pas fait :
  - versions citées : EF Core et JwtBearer 10.0.15, Npgsql EF 10.0.4, Testcontainers 4.17 et
    image `pgvector/pgvector:0.8.7-pg18` des tests d'API (architecture) ; Ollama 0.40.18 et
    Garage v2.6.0, montés par Dependabot (exploitation) ; le serveur MCP compté parmi les
    services facultatifs du compose ;
  - schéma de la découverte (Configuration § 4.2) : SNMP v3, SSH, WinRM, Proxmox VE et vCenter,
    faits le 2026-10-19 (CFG-51 à CFG-57), n'y sont plus « à venir » ; seul l'agent nomade l'est ;
  - arborescence du frontend de l'architecture (§ 7), restée à l'état d'avant les modules :
    rail d'espaces, palette, fiche commune, une configuration par pratique ;
  - synthèse des règles : la console d'administration (ADM, 20 règles) et la navigation en
    espaces (NAV, 9 règles) n'y étaient pas comptées ; elles le sont, toutes faites : 442 ✅,
    23 🔜 ;
  - README : la navigation en espaces, la palette « Aller à » et « + Nouveau », en français et
    en anglais ;
  - journal des versions : les 17 notes en attente dans `changelog.d/` versées dans « Non
    publié », rangées par rubrique.
- **Pourquoi** : la passe du lundi 2026-11-30 n'a pas eu lieu, et les mises à jour de
  Dependabot ne touchent pas la documentation. Les notes de plusieurs rubriques (`### Modifié`
  puis `### Corrigé` dans un même fichier) ne se versent pas correctement par
  `scripts/changelog.py --assembler`, qui ne lit que la première rubrique et recopie les
  suivantes dans le corps : l'assemblage est fait à part, et le défaut du script signalé.
- **Vérifié le 2026-12-05** : les notes de la release v1.0.0 ne citent plus d'édition d'ITIL ;
  l'aperçu social du dépôt est encore l'image de partage du 2026-11-27, celle du 2026-12-01
  ([#470](https://github.com/chrraj7/S-Aloha/pull/470)) reste à téléverser par le mainteneur.
- **Soldé du plan d'action** : Q2 (CI), fait le 2026-10-06 et étendu depuis ; la mention des
  issues #120 à #126, toutes faites.
- **Documentation** : `README.md`, `CHANGELOG.md`, `docs/action-plan.md`,
  `docs/reference/architecture.md`, `docs/reference/operations.md`,
  `docs/reference/practices/readme.md`, `docs/reference/practices/service-configuration-management.md`
- **Commit** : maintenance documentaire du 2026-12-05
