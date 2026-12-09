# 2026-12-09 — Cartographie et résilience (F19, étape 3) : la résilience

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : étape 3 du chantier [F19](../../plan-action.md#cartographie-de-la-cmdb-et-résilience-f19) ([référence](../../reference/cartographie-et-resilience.md)).
  - **Simulation d'une panne** sur la carte (CAR-12). Le calcul se fait dans l'interface, sur les
    arêtes de la carte (`touchedBy`). La panne se choisit aussi au clavier, par une liste.
  - **Écarts de continuité** d'un service (CAR-13) : dans la carte du service (`coherence`), avec
    les nœuds marqués, et dans `GET /api/services/continuity`.
  - **Composants critiques** (CAR-14), calculés depuis les services et les applications Vitale
    en remontant leurs dépendances.
  - **Plan de reconstruction d'un service** (CAR-16, CAR-18) :
    - vagues par tri topologique ;
    - fin au plus tôt et chemin critique ;
    - CI sans durée et cycle signalés ;
    - export CSV côté API (`?format=csv`), protégé contre l'injection de formules.
  - **Tests de restauration à refaire** (CAR-17) : dans la console (Mon travail, Relances) et dans
    `GET /api/configuration-items/restoration-due`.
  - **Page Configuration › Résilience** (`/configuration/resilience`) et onglet « Reconstruction »
    d'un service.
  - Calculs dans `Resilience.cs`. Les clés des CI d'un autre périmètre y sont numérotées comme
    sur la carte.
- **Décision du mainteneur, le même jour** (étape 5) : la cartographie et la résilience,
  « pilier de NIS 2 », seront **mises en avant** à la livraison. Plus tard viendront le **suivi
  des exercices** et le **pilotage de la capacité de reconstruction** de l'organisation (plan
  d'action, § F19, « Suite décidée »).
- **Vérification** :
  - tests de l'API : `ResilienceTests`, 4 nouveaux, et `CartographyTests`, 6, au vert :
    - vagues et durée de 6 h sur un graphe construit pour l'occasion ;
    - export CSV ;
    - cycle ;
    - écarts de RTO et de RPO ;
    - composants critiques (service Élevée, application Vitale) ;
    - tests à refaire dans la console ;
  - tests de l'interface : 461 au vert ;
  - simulation et marquage des écarts vus sur le banc d'essai hors du dépôt ;
  - `scripts/check-docs.py` sans erreur.
- **Documentation** :
  - `cartographie-et-resilience.md` : CAR-12 à CAR-14 et CAR-16 à CAR-18 ✅ ; routes
    `restoration-due` et `continuity` ;
  - `processus/gestion-de-la-configuration.md` : console ;
  - `processus/gestion-des-niveaux-de-service.md` ;
  - `processus/readme.md` : 503 ✅, 4 🔜 ;
  - `frontend.md`, `architecture.md` ;
  - `docs/plan-action.md` : étape 3, étape 5 décidée, suite décidée ;
  - note `changelog.d/car-resilience.md`.
- **Suite** : étape 4, la preuve NIS 2 calculée, les indicateurs et l'outil MCP `service_map`.
- **Commit** : cartographie et résilience, étape 3 (CAR-12 à CAR-14, CAR-16 à CAR-18)
