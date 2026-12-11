# 2026-12-08 — Rédaction assistée, côté interface (F17, étape 3)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `frontend/src/core/components/AssistedDraft.jsx`.
  - `IncidentKnowledge` : sur la fiche incident, la rédaction assistée activée, un encadré « Connaissance » pour un incident Résolu ou Clos dont la résolution est renseignée. Il liste les articles reliés, ou montre l'invite calculée sans modèle (RED-02).
  - `ProblemReview` : sur la fiche problème, pour un gestionnaire du périmètre, dès qu'un des incidents reliés (10 lus au plus) est majeur.
  - `AssistedDraft`, commun aux deux : la tâche n'est proposée que si l'Admin la propose. La dernière demande de l'utilisateur sur la fiche est relue toutes les 3 secondes tant qu'elle est ouverte ; un échec montre son motif et « Réessayer ».
  - Le brouillon prêt s'ouvre en relecture côte à côte (`.draft-panes`, deux volets à la hauteur de l'écran, l'un sous l'autre sur un écran étroit). Au-dessus : les avertissements (motifs du brouillon) et la fiche changée.
  - Un article se modifie (type, titre, résumé, contenu avec aperçu Markdown, mots-clés), puis « Créer le brouillon d'article » mène à l'article créé. La revue remplit la description par la modification du problème (`X-S-Aloha-Proposal`, description combinée comme l'API). « Refaire » écarte puis redemande ; « Écarter » écarte.
  - `AssistedDraftingSettings` : les réglages de l'Admin.
  - Espace Assistance : une section « Rédaction assistée ».
- **Pourquoi** : troisième étape du chantier F17 ([ADR-0030](../../decisions/adr-0030-redaction-assistee.md)).
- **Limite** : la durée habituelle d'une demande n'est pas affichée ; elle viendra de la mesure (étape 4).
- **Essais** : `AssistedDraft.test.jsx` (8 tests) :
  - invite sans demande avant le clic, puis « En préparation… » ;
  - pas d'invite pour un incident ouvert ou déjà relié à un article ;
  - échec avec motif et nouvel essai ; tâche retirée par l'Admin ;
  - relecture avec avertissements et fiche changée, article modifié créé puis ouvert ;
  - « Refaire » ;
  - revue ajoutée sous son intertitre ; pas de revue sans incident majeur ;
  - réglages enregistrés.
  - Toute la suite de l'interface (441 tests) et sa construction.
- **Fichiers** : `frontend/src/core/components/AssistedDraft.jsx`, `frontend/src/core/pages/admin/AssistedDraftingSettings.jsx`, `OptionalFeatures.jsx`, `frontend/src/modules/incident-management/pages/IncidentDetail.jsx`, `frontend/src/modules/problem-management/pages/ProblemDetail.jsx`, `frontend/src/modules/registry.js`, `frontend/src/api.js`, `frontend/src/styles.css`, leurs tests
- **Documentation** :
  - `docs/reference/redaction-assistee.md` : RED-02, RED-08, RED-09, RED-13 ✅, § 4 ;
  - `docs/reference/fonctionnalites-optionnelles.md` ;
  - `docs/reference/frontend.md` ;
  - `docs/reference/processus/readme.md` (484 ✅, 2 🔜) ;
  - `docs/plan-action.md`, `README.md`, `docs/readme.md` ;
  - note du journal des versions.
- **Commit** : F17 étape 3
