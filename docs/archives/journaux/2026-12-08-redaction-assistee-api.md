# 2026-12-08 — Rédaction assistée, côté API (F17, étape 1)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : fonctionnalité `assisted-drafting` au catalogue (dépendance obligatoire : le modèle
  de langage, OPT-03) ; demandes de brouillon (`AssistedDraftingRequests`, RED-04) par
  `POST /api/assisted-drafting/requests` : article depuis un incident Résolu ou Clos dont la
  résolution est renseignée, pour qui voit l'incident ; revue depuis un problème relié à un
  incident majeur visible, pour qui peut le modifier (RED-01, RED-03). Une seule demande ouverte
  par tâche et par fiche (index unique filtré, 409), une limite par utilisateur et par heure (429),
  l'échec sans compte rendu dans le délai ; événement `drafting.requested` au fil. La demande garde
  le compte, les groupes et les rôles par périmètre du demandeur : le conteneur lit la demande,
  puis la fiche (incident avec ses enfants visibles, ou problème), ses liens, ses commentaires
  (notes de travail selon SOC-24) et sa chronologie avec ces droits, sur le port interne. Le
  brouillon se dépose par `POST /internal/proposals` avec `requestId` : il porte le demandeur, seul
  à le voir, l'écarter ou l'accepter, et termine la demande. Champs `article` (incident, JSON du
  type, titre, résumé, contenu et mots-clés) et `description` (problème) ; `Proposals.After`
  passe en `text`. Accepter un article : `POST /api/assisted-drafting/proposals/{id}/article`,
  par la création commune des articles (Brouillon, périmètre de l'incident, lien vers lui) ;
  accepter une revue : `PUT /api/problems/{id}` avec `X-S-Aloha-Proposal`, acceptée si la
  description vaut la revue seule ou l'ancienne description suivie de la revue sous
  « ## Revue de l'incident majeur ». Un brouillon n'est jamais périmé : la liste des propositions
  le signale `changed` quand la fiche a changé depuis la demande. Origine « Rédaction assistée »
  au journal. Réglages de l'Admin (RED-13) ; demandes purgées à 90 jours et supprimées avec leur
  fiche (RED-14). Interface : l'encadré « Suggestions du tri assisté » de la fiche incident ignore
  les brouillons, qui auront leur relecture propre (étape 3) : sans cela, un brouillon déposé y
  paraîtrait avec un « Appliquer » refusé.
- **Pourquoi** : première étape du chantier F17 ([ADR-0030](../../decisions/adr-0030-redaction-assistee.md)),
  commencée sans attendre le lancement sur décision du mainteneur du 2026-12-07 au soir.
- **Choix** : les sources se lisent avec les droits gardés à la demande, et non par des
  périmètres passés en paramètre, pour que les notes de travail suivent la même règle que
  l'API publique (déclarant, responsable, gestionnaire). La règle des notes est désormais
  partagée (`CommentsController.NotesAllowed`). Les bornes des réglages, que la spécification ne
  fixait pas, sont consignées dans RED-13.
- **Essais** : `AssistedDraftingTests` (9 tests : coupée = absente ; demande, 409, 404 hors
  périmètre, incident ouvert ou sans résolution, fil ; limite par heure, délai dépassé, tâche
  retirée, bornes et traçabilité des réglages ; notes de travail lues par le gestionnaire et non
  par le déclarant, demande finie fermée aux lectures ; revue refusée à l'agent, enfant d'un autre
  périmètre absent, vu de l'Admin ; brouillon d'article caché aux autres, accepté malgré une
  clôture, article relié et tracé, publication refusée au seul rédacteur ; brouillon modifié
  compté corrigé ; revue acceptée sous son intertitre, rejetée puis redemandée ; purge à 90 jours
  et suppression avec la fiche) ; `OptionalFeaturesTests` (catalogue, OPT-03 pour la rédaction
  assistée) ; toute la suite de l'API ; `Proposals.test.jsx` (brouillon absent des suggestions,
  en échec sans le filtre) et toute la suite de l'interface ; construction de l'interface.
- **Fichiers** : `backend/Core/Features/AssistedDrafting.cs`, `Proposals.cs`,
  `InternalProposalsController.cs`, `FeatureEvents.cs`, `FeatureSettings.cs`,
  `OptionalFeatures.cs`, `backend/Core/Records/RecordController.cs`,
  `backend/Core/Comments/CommentsController.cs`, `backend/Core/Auth/Principals.cs`,
  `backend/Core/Audit/AuditEntry.cs`, `backend/Core/Data/AppDbContext.cs`, migration
  `AssistedDraftingRequests`, `backend/Modules/KnowledgeManagement/Controllers/KnowledgeController.cs`,
  `frontend/src/core/components/Proposals.jsx`, leurs tests
- **Documentation** : `docs/reference/redaction-assistee.md` (RED-10 ✅, part d'API de RED-03,
  RED-04, RED-09, RED-13, RED-14, § 5), `docs/reference/fonctionnalites-optionnelles.md` (OPT-03,
  OPT-08, OPT-12 à OPT-15), `docs/reference/base-de-donnees.md`,
  `docs/reference/processus/readme.md` (473 ✅, 13 🔜), `docs/plan-action.md` (§ F17 : le code
  commence avant le lancement), note du journal des versions
- **Commit** : F17 étape 1 (#534)
