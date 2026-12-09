# 2026-12-09 — Cartographie et résilience (F19, étape 1) : les trois tiers, le modèle et l'API

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : étape 1 du chantier [F19](../../plan-action.md#cartographie-de-la-cmdb-et-résilience-f19)
  ([référence](../../reference/cartographie-et-resilience.md)) :
  - type de CI « Données », avec un RTO, un RPO et la sensibilité RGPD (CAR-02) ;
  - relations *Possède*, *Lit* et *Écrit*, d'une application vers des données. Elles propagent
    la perte des données à l'application, et des données ont un seul propriétaire (CAR-03,
    aussi pour la CMDB assistée) ;
  - RTO et RPO cibles d'un service (CAR-04) ;
  - cartes d'un service, d'un CI et de la CMDB filtrée, en trois tiers, bornées à 500 nœuds.
    Un CI d'un autre périmètre y figure sans être décrit (CAR-01, CAR-05 à CAR-08) ;
  - service dégradé de proche en proche, avec le chemin sur la fiche du service (CFG-18
    étendue, CAR-09) ;
  - fiche de reconstruction et tests de restauration côté API (CAR-15, CAR-17).

  Le graphe de propagation, privé à la vue d'impact, devient partagé (`ImpactGraph`), sans
  changer la vue d'impact. Migration `CartographyResilience`.
- **Pourquoi** : préparer la carte (étape 2) et la reconstruction dès le modèle, comme décidé à
  l'ouverture du chantier.
- **Décision du mainteneur, le même jour** : la carte garde les **trois tiers** de la
  proposition, sans les changer : Tier 2 Métier, Tier 1 Applications et données, Tier 0
  Infrastructure et composants techniques. Les quatre bandes spécifiées le matin sont retirées
  (CAR-01, ADR-0031, plan, glossaire, configuration, interface). Le modèle à trois couches de
  la CMDB reste tel quel ; le Tier 0 en réunit les couches « Infrastructure technique » et
  « Matériel ».
- **Vérification** :
  - tests de l'API : 552 au vert, dont 6 nouveaux (`CartographyTests`) ;
  - contrat des réponses : instantané mis à jour (`rtoHours`, `rpoHours` du service) ;
  - tests de l'interface : 444 au vert, avec le chemin de dégradation ;
  - `scripts/check-docs.py` et `scripts/changelog.py` sans erreur.
- **Documentation** : `cartographie-et-resilience.md` (trois tiers ; CAR-01 à CAR-09 ✅ ;
  CAR-15 et CAR-17, API faite), `adr-0031`, `processus/gestion-de-la-configuration.md` (droits,
  socle du CI, CFG-02, CFG-05, CFG-18), `processus/gestion-des-niveaux-de-service.md`,
  `processus/readme.md` (494 ✅, 13 🔜), `base-de-donnees.md`, `architecture.md`, `frontend.md`,
  `glossaire.md`, `docs/readme.md`, `docs/plan-action.md`, note `changelog.d/car-modele-api.md`.
- **Suite** : étape 2, l'interface de la carte (React Flow) et l'onglet « Reconstruction ».
- **Commit** : cartographie et résilience, étape 1 (CAR-01 à CAR-09 ; CAR-15, CAR-17 côté API)
