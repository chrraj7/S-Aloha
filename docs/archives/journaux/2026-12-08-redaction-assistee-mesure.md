# 2026-12-08 — Rédaction assistée, mesure et jeu d'essai (F17, étape 4)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  - **Mesure** (RED-11) : `GET /api/admin/assisted-drafting/metrics` (Admin). Par tâche, sur 30 et 90 jours :
    - décisions des brouillons ;
    - part du texte modifiée des brouillons corrigés : distance d'édition sur les mots, rapportée au plus long des deux textes (2 000 mots comparés au plus) ;
    - brouillons écartés par la forme et par les faits (comptes rendus du conteneur) ;
    - demandes terminées et en échec, durée moyenne et la plus longue ;
    - pour les articles, la part publiée dans les 30 jours : première version publiée (KB-15) de l'article créé, dont l'identifiant est désormais gardé dans la valeur retenue du brouillon.
  - **Reporting des gestionnaires** (REP-70) : une partie « Rédaction assistée » (décisions par tâche, périmètres gérés, export CSV), et l'onglet s'ouvre aussi quand seule la rédaction assistée est activée.
  - **Durée habituelle** : `GET /api/assisted-drafting/settings` rend aussi la médiane des demandes terminées sur 30 jours, affichée pendant la préparation.
  - **Interface** : la mesure dans `AssistedDraftingSettings`, une tâche surtout rejetée signalée.
  - **Jeu d'essai** (RED-12) : `demo/donnees/redaction-assistee.json`, 30 incidents résolus (dont des noms d'hôte, adresses, numéros de série et courriels, pour la pseudonymisation et RED-08) et 6 incidents majeurs avec leur problème, leur chronologie en UTC, leurs enfants et leurs commentaires. Chaque fiche porte ses faits attendus.
  - **Calibrage** : `DraftingCalibrationTests` vérifie toujours le jeu ; sur demande (`RED_CALIBRATION_URL`), il lance la mesure sur un vrai modèle et écrit un compte rendu avec 10 brouillons à noter.
- **Pourquoi** : quatrième étape du chantier F17 ([ADR-0030](../../decisions/adr-0030-redaction-assistee.md)).
- **Reste** : la mesure sur un modèle du SI (l'AMD, à la demande du mainteneur), puis les valeurs par défaut (une tâche sous 70 % coupée) ; RED-12 reste 🔜 jusque-là.
- **Essais** :
  - `AssistedDraftingTests` (API) : mesure (corrigé avec part modifiée, publié sous 30 jours, fait écarté, demande terminée, revue rejetée, publication nulle pour une revue), refusée au gestionnaire, reporting du gestionnaire, durée habituelle ;
  - `AssistedDraft.test.jsx` : durée habituelle, mesure dans les réglages ;
  - `Reporting.test.jsx` : onglet ouvert par la seule rédaction assistée ;
  - `DraftingCalibrationTests` : jeu de 30 et 6 fiches, faits présents dans les sources ;
  - suites du conteneur (80), de l'API et de l'interface (443), construction de l'interface.
- **Fichiers** :
  - API : `backend/Core/Features/AssistedDraftingMetrics.cs`, `AssistedDrafting.cs`, `backend/Core/Pilotage/DashboardController.cs`, `backend/Modules/KnowledgeManagement/Controllers/KnowledgeController.cs` ;
  - interface : `frontend/src/core/pages/admin/AssistedDraftingSettings.jsx`, `frontend/src/core/pages/reporting/AssistedTab.jsx`, `frontend/src/core/pages/Reporting.jsx`, `frontend/src/core/components/AssistedDraft.jsx`, `frontend/src/api.js` ;
  - jeu d'essai : `demo/donnees/redaction-assistee.json` ;
  - leurs tests.
- **Documentation** : `docs/reference/redaction-assistee.md` (RED-11 ✅, RED-12 préparée), `docs/reference/reporting.md` (REP-70), `docs/reference/processus/readme.md` (485 ✅, 1 🔜), `docs/plan-action.md`, `README.md`, `docs/readme.md`, note du journal des versions
- **Commit** : F17 étape 4
