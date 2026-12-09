# 2026-12-09 — Cartographie et résilience (F19, étape 4) : preuve NIS 2, indicateurs, outil MCP

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : étape 4 du chantier [F19](../../plan-action.md#cartographie-de-la-cmdb-et-résilience-f19) ([référence](../../reference/cartographie-et-resilience.md)) ; avec elle, **les 21 règles CAR sont faites**.
  - **Preuve calculée de la résilience** (CAR-19, `ResilienceEvidence.cs`), sur le modèle de NIS-25 :
    - thématiques « Cartographie des systèmes d'information », « Continuité et reprise d'activité » et « Exercices, tests et entraînements » ;
    - calcul dans le seul périmètre de l'évaluation ;
    - type `resilience`, une par réponse, à côté de celle de la découverte ;
    - citée par son titre daté dans l'export.
  - **Indicateurs de la résilience** (CAR-20) : section de l'onglet Configuration et inventaire du reporting, pour les gestionnaires et leurs périmètres, et son export CSV.
  - **Outil MCP `service_map`** (CAR-21) :
    - carte d'un service, avec ses écarts et son ordre de reconstruction ;
    - carte d'un CI ;
    - les clés calculées de la carte (`kind`, `key`, `source`, `target`) sont rangées parmi les champs structurels du `Shaper` ; un message d'écart reste rangé comme saisi (MCP-07) ;
    - « Mon travail » porte les tests de restauration à refaire.
- **Pourquoi** : faire de la cartographie une preuve de résilience pour NIS 2, décision d'ouverture du chantier.
- **Vérification** :
  - tests de l'API : `ResilienceEvidenceTests`, 2 nouveaux ;
  - tests des fonctionnalités : 92 au vert, dont le serveur MCP ;
  - tests de l'interface : 464 au vert ;
  - `scripts/check-docs.py` sans erreur.
- **Documentation** :
  - `cartographie-et-resilience.md` (CAR-19 à CAR-21 ✅) ;
  - `processus/conformite-nis2.md` (preuves, route, lien) ;
  - `reporting.md` (§ 8) ;
  - `serveur-mcp.md` (MCP-05, outils) ;
  - `processus/readme.md` (506 ✅, 1 🔜) ;
  - `docs/plan-action.md` (F19 fait ; restent les captures et la mise en avant) ;
  - note `changelog.d/car-nis2.md`.
- **Suite** : étape 5, les captures, à la demande du mainteneur, et la mise en avant, décidée ; plus tard, le suivi des exercices et le pilotage de la capacité de reconstruction.
- **Commit** : cartographie et résilience, étape 4 (CAR-19 à CAR-21)
