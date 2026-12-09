# 2026-12-09 — Spécifie la cartographie de la CMDB et résilience (F19) : CAR-01 à CAR-21, ADR-0031 proposé

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : spécification du chantier **F19**, la cartographie de la CMDB et résilience
  ([document de référence](../../reference/cartographie-et-resilience.md), 21 règles CAR en lot 3,
  [ADR-0031](../../decisions/adr-0031-cartographie-et-resilience.md) proposé, chantier
  [F19](../../plan-action.md#cartographie-de-la-cmdb-et-résilience-f19)). La CMDB se dessine en
  quatre couches (services du catalogue, applications et données, infrastructure technique,
  matériel), à l'échelle d'un service, d'un CI ou de la CMDB filtrée, par React Flow. Les données
  deviennent un type de CI, avec les relations *Possède*, *Lit* et *Écrit*. Les services gagnent
  un RTO et un RPO cibles. Chaque CI peut porter une fiche de reconstruction, d'où se calculent
  l'ordre de reconstruction en vagues et la durée estimée par le chemin critique. Une preuve
  calculée sert les exigences NIS 2 de cartographie, de continuité et d'exercices.
- **Pourquoi** : proposition du mainteneur du même jour, déposée sur `main` (#544) : représenter
  la CMDB autrement qu'un inventaire, pour la résilience de l'organisation (NIS 2), et préparer
  dès maintenant la reconstruction. La revue de la proposition a montré qu'une moitié existait
  déjà (relations, impact transitif, services touchés, RTO et RPO des applications) ; restaient
  l'entrée par le service, le dessin, les données, la continuité et la reconstruction.
- **Décisions du mainteneur** : recommandations de la revue retenues (catalogue des services
  comme couche métier, type Données dès le modèle, trois volets spécifiés d'un coup, analyse
  d'impact métier hors du chantier, code aussitôt), sauf le dessin : **React Flow**, et non un SVG
  natif. La pile TypeScript, Tailwind et Shadcn/UI de la proposition n'est pas retenue (ADR-0004,
  ADR-0005). La proposition est retirée du dépôt une fois le chantier ouvert.
- **Documentation** : `docs/reference/cartographie-et-resilience.md`,
  `docs/decisions/adr-0031-cartographie-et-resilience.md` et l'index des décisions,
  `processus/gestion-de-la-configuration.md` (en-tête, § 3.1, § 3.2, CFG-02, CFG-05, CFG-18,
  liens), `processus/gestion-des-niveaux-de-service.md` (champs du service, SLM-01, liens),
  `processus/conformite-nis2.md` (liens), `processus/readme.md` (synthèse : 485 ✅, 22 🔜),
  `architecture.md`, `frontend.md`, `serveur-mcp.md`, `glossaire.md`, `docs/readme.md`,
  `docs/plan-action.md` (§ F19 ; #478 faite) ; `docs/F19_Service_Mapping_Resilience_SAloha_v2.md`
  supprimé.
- **Suite** : étape 1, le modèle et l'API.
- **Commit** : spécification de la cartographie de la CMDB et résilience (CAR-01 à CAR-21, ADR-0031)
