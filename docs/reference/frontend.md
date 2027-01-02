# 🖥️ Frontend

> React 19 + Vite 8 + react-router 7, servi par nginx. Aucune bibliothèque de composants : CSS natif à jetons ([ADR-0004](../decisions/adr-0004-conserver-le-stack-dotnet-react.md), [ADR-0005](../decisions/adr-0005-langage-visuel-a-jetons-en-css-natif.md)).

<sub>[← Documentation](../readme.md) · [Produit](produit.md) · [Règles métier](regles-metier.md) · [Architecture](architecture.md) · [Base de données](base-de-donnees.md) · [Frontend](frontend.md) · [Exploitation](exploitation.md) · [Sécurité](securite.md) · [Glossaire](glossaire.md)</sub>

## Structure

```
frontend/
├── index.html                    # métadonnées, script de thème avant rendu
├── nginx.conf                    # sert le build, proxifie /api/ vers le service api
├── public/favicon.svg            # emblème sur tuile marine (ADR-0021)
└── src/
    ├── main.jsx
    ├── api.js                    # client fetch (cookie de session HttpOnly, en-tête X-Tafarina, ADR-0018) ; 401 ⇒ retour /login
    ├── App.jsx                   # déclaration des routes
    ├── styles.css                # jetons, thèmes, composants — voir § Design
    ├── assets/fonts/             # Geologica, IBM Plex Sans et Mono (woff2, OFL)
    ├── core/                     # socle UI, transverse aux processus
    │   ├── about.js              # URL du code source et licence (AGPLv3, VITE_SOURCE_URL)
    │   ├── fields.js             # champs communs (titre, description, responsable AD), formats de date, heure de l'organisation (ORG-11 à ORG-14)
    │   ├── organisation.js       # organisation lue sans connexion avant le premier affichage, relue après un réglage : identité et fuseau, useOrganisation (GET /api/organisation, ORG-07)
    │   ├── features.js           # fonctionnalités optionnelles activées (GET /api/features), useFeatures, OPT-04
    │   ├── itemTypes.js          # types reliables → libellé et page (miroir de ItemLinks côté API)
    │   ├── navigation.js         # arbre de la navigation : espaces visibles, entrée active, palette (NAV-01 à NAV-05)
    │   ├── navMemory.js          # épinglés et récents, dans le navigateur (NAV-06)
    │   ├── useNavCounters.js     # compteurs des files (GET /api/console/counters, NAV-04)
    │   ├── useLive.js            # lecture « en direct » : relecture périodique tant que la page est à l'écran, données périmées dites telles (SCM-26)
    │   ├── useManagerOn.js       # gestionnaire du périmètre d'un enregistrement, comme IsManager de l'API (PER-06)
    │   ├── useManagesPerimeter.js # gestionnaire d'au moins un périmètre, pour les référentiels sans périmètre (PER-13)
    │   ├── components/
    │   │   ├── Layout.jsx        # rail d'espaces et panneau (bureau) / tiroir (mobile), depuis le registre (ADR-0027)
    │   │   ├── CommandPalette.jsx # palette « Aller à » (Ctrl K) : pages, récents, créations, fiche par référence
    │   │   ├── ThemeToggle.jsx   # bascule clair / sombre
    │   │   ├── icons.jsx         # icônes SVG en ligne
    │   │   ├── DirectoryPicker.jsx # recherche dans l'annuaire AD (utilisateur ou groupe)
    │   │   ├── RaciEditor.jsx    # éditeur RACI (rôle + DirectoryPicker)
    │   │   ├── RecordList.jsx    # registre d'un processus : filtres, création, tableau
    │   │   ├── RecordDetail.jsx  # fiche : en-tête d'action, ce qui presse, onglets, contexte
    │   │   ├── RecordActions.jsx # étapes en boutons nommés et leurs boîtes, « ⋯ Plus »
    │   │   ├── RecordBlocks.jsx  # informations en lecture par blocs, « Modifier » par bloc
    │   │   ├── RecordForm.jsx    # formulaire décrit par des champs ; conversions API ↔ formulaire
    │   │   ├── Loading.jsx       # chargement commun : squelette annoncé (role="status", aria-busy), page ou zone
    │   │   ├── OrganisationBrand.jsx # co-marquage (ORG-02 à ORG-06) : logo, en-tête du panneau, carte de connexion, contact du support
    │   │   ├── Notice.jsx        # message de retour commun : erreur annoncée (role="alert"), réussite, avertissement, information
    │   │   ├── ConfirmDialog.jsx # boîte de confirmation commune ; confirmAction() rend une promesse
    │   │   ├── CopyButton.jsx    # « Copier » qui confirme, repli sans presse-papiers
    │   │   ├── StatusBadge.jsx   # badge de statut selon la tonalité déclarée
    │   │   ├── DataTable.jsx     # tableau commun : en-têtes de colonne, valeur vide en « — », carte par ligne sur téléphone
    │   │   ├── Tabs.jsx          # onglets selon le motif ARIA « Tabs » : panneaux reliés, flèches, Début et Fin (useTabs)
    │   │   ├── Comments.jsx      # fil de commentaires d'une fiche, public ou note de travail (SOC-24)
    │   │   ├── PerimeterSelect.jsx # choix du périmètre (création, déplacement), masqué avec un seul périmètre ; core/usePerimeters.js
    │   │   ├── ServiceSelect.jsx # choix du service dans le catalogue (SLM-10) ; core/useServices.js (withServices pour les configurations)
    │   │   ├── Markdown.jsx      # rendu Markdown sûr (éléments React, jamais de HTML brut), KB-10
    │   │   ├── CategoryInput.jsx # catégorie choisie dans la liste de la pratique, saisie libre sans liste (ADM-51) ; core/useCategories.js (ADM-50)
    │   │   ├── FeatureGate.jsx   # page d'une fonctionnalité optionnelle coupée : dit pourquoi et où l'activer (OPT-04)
    │   │   ├── KnowledgeSearch.jsx # « Chercher d'abord » : une question sur articles, problèmes et incidents résolus (KB-04, RAG-05)
    │   │   ├── SearchHits.jsx    # résultats d'une recherche : comment trouvé (mots, sens), lien en un clic vers l'enregistrement (RAG-09)
    │   │   ├── SimilarCases.jsx  # cas similaires d'une fiche (RAG-06)
    │   │   ├── TypingSuggestions.jsx # cas similaires dès la saisie du titre d'un incident ou d'une demande (RAG-11)
    │   │   └── LinkedItems.jsx   # éléments liés (tous processus), ajout par référence
    │   └── pages/
    │       ├── Login.jsx         # panneau de marque (fonctionnalités : FEATURES), formulaire AD
    │       ├── Console.jsx       # « Ma console », orientée action
    │       ├── Preferences.jsx   # préférences de notification par courriel (SOC-22) ; AccessTokensPage (jetons d'accès, MCP-03)
    │       ├── SearchIndexAdmin.jsx # état et reconstruction de l'index de recherche (Admin)
    │       ├── admin/            # Perimeters, PerimeterDetail, Users, Organisation, PlatformSettings, Health, AuditLog, Duplicates
    │       ├── settings/         # Categories
    │       ├── Reporting.jsx     # tableau de bord à onglets, filtres période et service, exports
    │       └── reporting/        # un composant par onglet, charts.jsx (graphiques SVG), exportCsv.js
    └── modules/
        ├── registry.js           # espaces, modules, sections, Assistance, créations — source unique de la navigation
        ├── problem-management/
        │   ├── components/       # FiveWhys, Ishikawa, FtaTree
        │   └── pages/            # Problems (registre commun), ProblemDetail (onglets), Actions
        ├── incident-management/          # config.jsx + pages Incidents, IncidentDetail
        ├── service-request-management/   # config.jsx + pages Requests, RequestDetail
        ├── change-enablement/            # config.jsx + pages Changes, ChangeDetail, ChangeSchedule, StandardChanges
        ├── service-configuration-management/ # config.jsx + pages ConfigurationItems, ConfigurationItemDetail, Inventory, Cartography, Staging, StagingAsset, DiscoverySettings ; map/ (cartographie F19 : layout.js en trois tiers, CmdbMapPanel, CmdbFlow chargé à part avec React Flow) ; components/Reconstruction
        ├── service-level-management/     # config.jsx + pages Services, ServiceDetail, Agreements, AgreementDetail
        ├── service-continuity-management/ # config.jsx (exercices) + pages Exercises, ExerciseDetail (participants), ses onglets ExercisePlan, ExerciseConduct (conduite en direct, SCM-13 à SCM-18, SCM-25), ExerciseRealization et ExerciseFindings, Programme (programme annuel, SCM-10), ExerciseReport (rapport imprimable, SCM-11), ContinuitySettings (réglages de l'Admin, SCM-27) ; components/ServiceProof (encadré Continuité de la fiche d'un service, SCM-34, SCM-37) ; ReconstructionCapacity (poste de pilotage de la capacité de reconstruction, SCM-30) et CapacityHistory (son évolution, SCM-32)
        ├── knowledge-management/         # config.jsx + pages Articles, ArticleDetail (onglet Lecture, cycle de l'article)
        ├── continual-improvement/        # config.jsx + pages Improvements, ImprovementDetail
        ├── compliance-assessment/        # config.jsx + pages Assessments, AssessmentDetail, ReferentialSettings
        ├── regulatory-notifications/     # config.jsx + pages Declarations, DeclarationDetail
        └── project-management/           # config.jsx, rights.js, pages Projects, ProjectDetail ;
                                          # components : Overview, Agile, BurndownChart, Registers, PartTable
```

### Modules décrits par configuration

Chaque module tient dans un `config.jsx` lu par les composants génériques
du socle (`RecordList`, `RecordDetail`) : client d'API (`api.js` › `records(path)`),
`basePath`, `linkType`, statuts avec tonalité (`tone` : `new`, `progress`, `wait`, `done`,
`bad`, `closed` — classes `.badge.t-*`), marque `manager` des statuts réservés et marque `ownAction` des statuts
qu'une action propre à la pratique pose avec ses données (ils ne sont pas des boutons d'en-tête), champs du
formulaire (`text`, `textarea`, `select`, `date`, `datetime`, `number`, `checkbox`, `person`, `checklist` : plusieurs
choix parmi des options, envoyés en tableau, comme les services visés d'un exercice),
colonnes du registre, badges et mentions de l'en-tête. Un champ peut dépendre des autres
valeurs et de l'enregistrement (`when(form, record)` : le portefeuille applicatif ne s'affiche
que pour une application, l'identification matérielle que pour un équipement ; sur un incident,
la résolution qu'au statut Résolu ou Clos, le motif d'attente qu'En attente, le motif de
réouverture qu'en rouvrant, le motif d'escalade qu'en changeant de responsable), être
obligatoire pour certains statuts seulement (`requiredIn`), porter une aide (`hint`, texte ou
fonction des valeurs) ; `type: 'heading'` est un intertitre de bloc, sans valeur. Une page n'ajoute que ce qui est
propre au processus :

- `tab = { label, render(record, reload) }` : l'**onglet propre à la pratique** — Conflits
  (changement), Relations et impact (CI), Accords (SLA) (service) ; une pratique à
  plusieurs onglets passe une **liste** `[{ label, render }]` (évaluation NIS 2 :
  Questionnaire, Synthèse, Comparaison ; changement : Conflits, Impact) ;
- `children(record, reload)` : complément de l'onglet **Informations** (ex. « Ouvrir un
  problème lié » et l'encadré « Cas similaires » sur un incident ; « Cas similaires » sur un
  problème ; services touchés et vérification sur un CI) ;
- `RecordList` accepte un `intro` affiché sous le titre du registre (bloc « Chercher
  d'abord » des connaissances).
- `urgent(record, reload, ui)` : ce qui presse, sous l'en-tête et avant les onglets (panne
  probable, frise des étapes légales d'une déclaration) ; `aside(record, reload, ui)` : la
  **colonne de contexte** de l'onglet Informations (suggestions du tri, même panne, cause
  sous-jacente, cas similaires ; vérification et découverte d'un CI, cycle et versions d'un
  article, F15, constats 56 et 71). Dans l'en-tête, l'auteur et chaque élément de `meta` restent
  d'un seul tenant (`.meta-item`, constat 59). `ui` ouvre une étape (`ui.step(statut)`, si `ui.can(statut)`)
  ou un champ (`ui.edit(clé)`).

**Fiche cible** (chantier F15, étape 6), seule fiche de toutes les pratiques depuis le retrait
de l'ancien formulaire d'édition :
- en-tête : statut, badges de la pratique, « Créé par », puis les mentions de la pratique (`meta(record)`), sur toute
  la largeur et séparées par un espace régulier ; une mention qui presse s'écrit `{ text, tone: 'bad' }` et sort du
  gris en badge (échéance de prise en charge ou de résolution dépassée d'un incident, demande en retard) ;
- onglet ouvert dans l'adresse : `?tab=historique` (nom de l'onglet sans accent ni espace, `tabSlug`) ; l'onglet par
  défaut ne s'écrit pas, un nom inconnu y ramène ; un lien peut donc mener à l'historique ou aux liens d'une fiche ;
- en-tête d'action : les étapes permises en **boutons nommés** (`stepLabel(de, vers)`, sinon le
  verbe du statut) ; chaque bouton ouvre une boîte qui ne demande que les champs de l'étape —
  ceux que le statut d'arrivée rend obligatoires (`requiredIn`) ou fait paraître (`when`), ou
  ceux que la pratique choisit (`stepFields(vers, record)`), avec des valeurs proposées
  (`stepDefaults`) et un aperçu (`stepPreview` : le contenu figé d'une déclaration) ; les champs
  exigés restés vides ailleurs bloquent l'étape (« À compléter d'abord dans la fiche ») ;
  `actions` : actions sans changement de statut (« Escalader… ») ; « ⋯ Plus » : transition
  forcée de l'Admin (motif obligatoire), changement de périmètre, suppression ;
  Le **bouton principal** (plein, en tête) est le premier pas qui avance : une étape que la pratique déclare
  `arrête` ou `recule` (`stepIntent(de, vers)` de sa configuration) reste en contour, et sans pas qui avance aucun
  bouton n'est plein — « Retirer », « Suspendre », « Archiver » ou « Rouvrir » ne sont jamais le bouton le plus
  visible (décision du mainteneur du 2026-12-12, issue 591 ; un projet en cours n'a pas de bouton plein)
- informations **en lecture par blocs** (`blocks : [{ title, fields }]`, sinon les intertitres,
  sinon un bloc), seuls les champs qui s'appliquent ; « Modifier » ouvre un bloc à la fois et
  n'envoie que ses champs, sur l'enregistrement le plus récent ; quitter un bloc modifié se
  confirme ;
- `defaultTab` : l'onglet ouvert d'abord, ou une liste par préférence (Lecture d'un article,
  Questionnaire d'une évaluation, Tableau sinon Backlog d'un projet).

`RecordDetail` affiche les onglets dans l'ordre **Informations → onglet de la pratique →
Liens** (Liens si `config.linkType`). Un onglet vide affiche un message explicite ; une
fiche s'ouvre sur Informations, sauf onglet par défaut. La fiche Problème est passée sur le
socle (F15, constat 53) : Informations · Analyse de cause racine · Actions correctives · Liens ·
Commentaires · Pièces jointes · Historique. Les étapes proposées sont le statut courant et ses
successeurs permis (`core/useTransitions.js`, graphe servi par l'API, SOC-05) ; celles réservées
aux gestionnaires ne paraissent pas pour les autres rôles. L'API reste seule juge.

Règle de dépendance : `modules/*` peut importer `core/*` ; `core/*` n'importe aucun module,
sauf le registre `modules/registry.js` (lu par `Layout`).

## Routes

| Route | Page | Place dans la navigation (espace › entrée) |
|---|---|---|
| `/login` | `core/pages/Login` | — (publique) |
| `/` | `core/pages/Console` | Pilotage › Ma console |
| `/reports` | `core/pages/Reporting` | Pilotage › Reporting |
| `/continuity/capacity` (`?perimeter=`, `?criticality=`, `?level=`, `?tab=`) | `modules/service-continuity-management/pages/ReconstructionCapacity` | Pilotage › Capacité de reconstruction (gestionnaires) |
| `/problems` | `modules/problem-management/pages/Problems` | Pratiques › Problèmes |
| `/problems/:id` | `modules/problem-management/pages/ProblemDetail` | Pratiques › Problèmes |
| `/actions` | `modules/problem-management/pages/Actions` | Pratiques › Problèmes |
| `/incidents`, `/incidents/:id` | `modules/incident-management/pages/*` | Pratiques › Incidents |
| `/requests`, `/requests/:id`, `/requests/catalog` | `modules/service-request-management/pages/*` (registre, fiche, catalogue de demandes) | Pratiques › Demandes |
| `/changes`, `/changes/schedule`, `/changes/models`, `/changes/:id` | `modules/change-enablement/pages/*` (registre, calendrier, modèles standard `StandardChanges`, fiche) | Pratiques › Changements |
| `/configuration`, `/configuration/:id` | `modules/service-configuration-management/pages/ConfigurationItems`, `ConfigurationItemDetail` | Cartographie › Registre des CI |
| `/configuration/inventory` | `modules/service-configuration-management/pages/Inventory` | Cartographie › Inventaire |
| `/configuration/resilience` (`?service=`, `?tab=critical`, `?tab=tests`, `?tab=services`) | `modules/service-configuration-management/pages/Resilience` | Reconstruction › Ordre de reconstruction |
| `/configuration/map` (`?ci=&depth=` : carte d'un CI ; sinon filtres `perimeter`, `environment`, `tier`, `type`, `criticality`, `service`) | `modules/service-configuration-management/pages/Cartography` | Cartographie › Cartographie |
| `/configuration/staging`, `/configuration/staging/:id` | `modules/service-configuration-management/pages/Staging`, `StagingAsset` | Cartographie › Sas de staging (gestionnaires) |
| `/configuration/assisted` | `modules/service-configuration-management/pages/AssistedCmdb` | Cartographie › CMDB assistée (gestionnaires, fonctionnalité activée) ; aussi Assistance › CMDB assistée |
| `/services`, `/services/:id`, `/agreements`, `/agreements/:id` | `modules/service-level-management/pages/*` | Cartographie › Catalogue des services ; Pratiques › Niveaux de service (accords) |
| `/continuity/exercises`, `/continuity/exercises/:id` | `modules/service-continuity-management/pages/Exercises`, `ExerciseDetail` | Reconstruction › Exercices |
| `/continuity/exercises/:id/report` | `modules/service-continuity-management/pages/ExerciseReport` | Reconstruction › Exercices (rapport d'exercice, à imprimer ; après une conduite, la courbe de rétablissement en heures depuis T0, SCM-11) |
| `/continuity/programme` (`?year=`, `?perimeter=`) | `modules/service-continuity-management/pages/Programme` | Reconstruction › Programme annuel |
| `/continuity/preparation` (`?perimeter=`) | `modules/service-continuity-management/pages/Preparation` | Reconstruction › Préparation (gestionnaires, SCM-41) |
| `/continuity/offline-kit` (`?perimeter=`) | `modules/service-continuity-management/pages/OfflineKit` | Reconstruction › Dossier hors ligne (gestionnaires, SCM-42) |
| `/knowledge`, `/knowledge/:id` | `modules/knowledge-management/pages/*` | Pratiques › Connaissances |
| `/improvements`, `/improvements/:id` | `modules/continual-improvement/pages/*` | Pratiques › Amélioration continue |
| `/assessments`, `/assessments/:id` | `modules/compliance-assessment/pages/Assessments`, `AssessmentDetail` | Conformité › Évaluations |
| `/regulatory-notifications`, `/regulatory-notifications/:id` | `modules/regulatory-notifications/pages/Declarations`, `DeclarationDetail` | Conformité › Déclarations |
| `/projects`, `/projects/:id` | `modules/project-management/pages/Projects`, `ProjectDetail` | Projets › Projets › Registre ; `?mine=1`, `?status=Cadrage`, `?status=En cours` : Mes projets, En cadrage, En cours |
| `/projects/portfolio` (`?perimeter=`) | `modules/project-management/pages/Portfolio` | Projets › Projets › Portefeuille |
| `/preferences` | `core/pages/Preferences` | Réglages › Mon compte › Préférences : notifications par courriel (SOC-22) ; aussi le menu du compte du rail |
| `/preferences/tokens` | `core/pages/Preferences` (`AccessTokensPage`, avec `AccessTokens`) | Réglages › Mon compte › Jetons d'accès (serveur MCP activé, MCP-03) ; aussi Assistance › Serveur MCP |
| `/settings/categories` | `core/pages/settings/Categories` | Réglages › Paramétrage › Catégories d'incident et de problème (gestionnaires) |
| `/settings/naming` | `modules/service-configuration-management/pages/AssistedCmdb` (`NamingConventions`) | Réglages › Paramétrage › Convention de nommage (gestionnaires, CMDB assistée activée) |
| `/settings/discovery` | `modules/service-configuration-management/pages/DiscoverySettings` | Réglages › Paramétrage › Découverte du réseau (gestionnaires) ; onglets `?tab=` : tâches, identifiants, fins de support, clés et certificats, constructeurs (OUI) |
| `/settings/nis2` | `modules/compliance-assessment/pages/ReferentialSettings` | Réglages › Paramétrage › Référentiel NIS 2 (Admin) |
| `/settings/continuity` | `modules/service-continuity-management/pages/ContinuitySettings` | Réglages › Paramétrage › Continuité (Admin) |
| `/admin/perimeters`, `/admin/perimeters/:id` | `core/pages/admin/Perimeters`, `PerimeterDetail` | Réglages › Administration › Accès › Périmètres (Admin) |
| `/admin/search` | `core/pages/SearchIndexAdmin` | Réglages › Administration › Plateforme › Index de recherche (Admin) |
| `/admin/users`, `/admin/organisation`, `/admin/platform`, `/admin/features`, `/admin/health`, `/admin/audit`, `/admin/duplicates` | `core/pages/admin/Users`, `Organisation`, `PlatformSettings`, `OptionalFeatures` (avec `TriageSettings` : réglages et mesure du tri, TRI-10, TRI-13 ; `AssistedCmdbSettings` : de la CMDB assistée, CMA-10, CMA-12 ; `AssistedDraftingSettings` : réglages de la rédaction assistée, RED-13 ; une carte par fonctionnalité, d'ancre `#<clé>`), `Health`, `AuditLog`, `Duplicates` | Réglages › Administration › Utilisateurs et rôles, Organisation, Fonctionnalités optionnelles, Messagerie et stockage, Santé, Journal d'audit, Nettoyage des doublons (Admin) |

Toutes les routes sauf `/login` passent par `Private` (jeton présent) et sont rendues dans
`Layout`. Les droits réels sont contrôlés par l'API.

Le registre commun (`RecordList`), celui des problèmes compris depuis le 2026-12-05 (F15,
constat 18), ouvre son formulaire de création quand l'adresse porte `?nouveau=1` et que
l'utilisateur peut créer (NAV-05). Le formulaire suit l'adresse : il se referme quand elle ne le
demande plus (retour au registre par le menu). Pendant la saisie, il prend la place de la liste et
de ses filtres (décision du mainteneur du 2026-12-12 : haut de 750 px, il repoussait toute la liste
hors de l'écran) ; « ← Retour au registre » le referme, rend la liste et retire la demande de
l'adresse, si bien qu'il ne revient ni au rechargement ni au retour d'une fiche.

**Registre commun** (chantier F15, étape 3) :
- filtres, recherche et page vivent dans l'adresse (`status`, `q`, `mine=1`, `page`, filtre
  propre au module, vue prédéfinie comme `major=1`) : une vue se partage, le retour depuis une
  fiche la retrouve ; changer un filtre ramène à la première page ;
- 25 lignes par page avec « 1–25 sur 214 » et « ‹ Précédent », « Suivant › », quand l'API
  pagine (`records(path).page`, total lu dans `X-Total-Count`) ; sinon la liste entière ;
- un chargement en échec s'annonce au-dessus de la liste avec « Réessayer », qui relance le même
  chargement ; le message s'efface au départ de chaque chargement, et une coupure du réseau se dit
  « Le serveur ne répond pas » plutôt que par le message du navigateur (#946) ;
  La pagination est un composant commun, `core/components/Pager.jsx` (étendue, « ‹ Précédent », « Suivant › »,
  rien quand tout tient sur une page) : registres, sas de staging, journal d'audit et suivi des actions correctives s'en servent.
- Un registre peut nommer son champ de recherche et son bouton (`searchLabel`, `searchSubmit`) : aux
  Connaissances, « Chercher d'abord » cherche par le sens (champ « Décrivez le symptôme », bouton « Chercher »)
  et le champ du registre s'appelle « Filtrer les articles ». Sur téléphone, la barre de filtres est une grille :
  la recherche et son bouton sur une ligne, chaque filtre sur la sienne, sous son libellé.
- Hors des registres, une barre de filtres emploie la même classe (`.registry-toolbar`) et le composant
  `core/components/FilterField.jsx` : chaque champ sous un libellé visible, jamais un texte d'invite seul
  (utilisateurs, journal d'audit, inventaire, cartographie, historique d'une fiche).
- le registre dit son ordre sous la barre de filtres (« Les plus récents d'abord. », ou « Trié par priorité, ordre
  croissant. » avec « Revenir aux plus récents ») ; les en-têtes Référence et Statut, et la colonne d'une pratique qui
  porte `sort` (Priorité, Échéance), sont des boutons : croissant, décroissant, puis retour à l'ordre par défaut ;
  le tri vit dans l'adresse (`sort=priority`, `sort=-priority`), part à l'API et s'annonce par `aria-sort` ;
- la référence et le titre de chaque ligne sont des liens ; trois lignes de squelette et
  `aria-busy` pendant le chargement ; champs de la barre libellés, barre en `role="search"` ;
- le formulaire de création se met en deux colonnes quand la pratique aide à la saisie : en
  tête de la colonne, ce qui remplit les champs (`config.createExtras` : suggestions du tri,
  même panne), puis les cas similaires, parfois longs ; il dit ce qui manque (« À renseigner :
  Titre, Impact. ») au lieu d'un bouton grisé muet ; `config.afterCreate(record, form)` est la
  suite propre à la pratique (rattacher l'incident créé à son parent, INC-16).

## Registre des modules

`frontend/src/modules/registry.js` est la **source unique de la navigation**
([ADR-0027](../decisions/adr-0027-navigation-en-espaces.md)). Il exporte :

- `SPACES` — les espaces du rail, dans l'ordre : **Pilotage**, **Pratiques**, **Projets**
  (`tone: 'projects'`), **Conformité** (`tone: 'compliance'`), **Assistance**
  (`tone: 'assist'`) et **Réglages** (`bottom: true`, au pied du rail) ; chacun avec un
  `label` et une `description` (menu volant du rail seul) ;
- `PILOTAGE` — Ma console (`/`, `end: true` : elle ne couvre que `/`) et Reporting ;
- `GROUPS` — les groupes de modules : **Pratiques** (`id: 'practices'`), **Projets**
  (`id: 'projects'`) et **Conformité** (`id: 'compliance'`, obligations hors ITIL : NIS 2,
  déclarations réglementaires, demain les référentiels importés) ;
- `MODULES` — les modules, dans l'ordre du cycle de vie pour les pratiques : `id`, `label`,
  `description`, `status` (`active` | `soon`), `group` (clé de `GROUPS` ; absent,
  `'practices'`, lu par `groupOf(module)`), `assisted` (clé de la fonctionnalité assistée qui
  alimente l'entrée : pastille « Assisté ») et, pour un module actif, `href` (point d'entrée),
  `routes` (préfixes d'URL qui l'activent) et `pages` (sous-entrées, toujours visibles dans
  le panneau). Une sous-entrée : `{ href, label, short?, roles?, feature?, counter?, assisted? }` ;
  `short` est le libellé affiché dans le panneau (« Registre »), `label` reste son nom
  accessible ; `counter` est la clé d'un compteur de file (`staging`, `assistedCmdb`,
  NAV-04) ;
- les espaces **Reconstruction** et **Cartographie** (`flat: true` dans `SPACES`) montrent à plat
  les pages des modules de leur `group` (`continuity`, `configuration`) : chaque page est une
  entrée du panneau, avec sa description et son icône (`icon`, clé de `PAGE_ICONS`), sans le
  nom de la pratique au-dessus. « Ordre de reconstruction » y mène à `/configuration/resilience` ;
  le catalogue des services y rejoint la Cartographie, les accords restent dans les Pratiques ;
- `SECTIONS` — les sections de l'espace Réglages : **Mon compte** (`id: 'account'`, tous :
  Préférences, Jetons d'accès si le serveur MCP est activé), **Paramétrage**
  (`id: 'settings'`, `roles: ['Manager','Admin']`) et **Administration**
  (`id: 'administration'`, `roles: ['Admin']`, `tone: 'admin'`). Une entrée :
  `{ href, label, description, icon, roles?, feature?, group?, assisted? }`, où `icon` est une
  clé de `SECTION_ICONS` **propre à l'entrée** : deux entrées de `PILOTAGE`, `MODULES` et
  `SECTIONS` ne partagent jamais une icône (vérifié par `Layout.rail.test.jsx`) ; `group`
  range les entrées d'Administration sous un sous-titre (Accès, Plateforme, Traçabilité et
  données) ;
- `ASSISTANCE` — l'espace Assistance : une section par fonctionnalité assistée (`feature`),
  avec ses raccourcis vers des pages qui existent ailleurs (NAV-07) ;
- `CREATIONS` — les créations de « + Nouveau » et de la palette, vers `…?nouveau=1` (NAV-05) ;
- `roles` (section, module, sous-entrée, création ; facultatif) : rôles qui voient l'entrée ;
  absent, tous. `visibleFor(entry, role, features)` décide (une entrée qui porte `feature`
  exige en plus que cette fonctionnalité optionnelle soit activée, OPT-04) ; la navigation
  masque les entrées réservées (l'API reste seule juge des droits). Toute la navigation reçoit
  le **rôle de gestionnaire** (`useManagesPerimeter`) et non le rôle AD : « Admin » pour
  l'Admin, « Manager » pour le gestionnaire d'au moins un périmètre, « User » sinon, le rôle
  AD tant que la liste n'est pas chargée (ADR-0014 D4, PER-03 ; vérifié par
  `Layout.perimeter.test.jsx`).

`frontend/src/core/navigation.js` en tire ce que montrent le rail, le panneau, le tiroir et
la palette : `navTree(role, features)` (espaces visibles, avec leurs blocs et leurs entrées ;
un espace ou une section sans entrée visible n'apparaît pas), `activeIn(space, location)`
(l'entrée et la sous-entrée actives), `homeSpace(tree, location)` (l'espace de la page
ouverte), `destinations(tree)` (les pages de la palette) et `creationsFor(role, features)`.
Ces fonctions sont vérifiées par `core/navigation.test.js`.

**Sous-entrée filtrée** : un `href` peut porter un filtre de registre
(`/problems?status=Erreur+connue`) ; la page lit ce filtre dans l'URL et adapte son titre.
Le filtre s'encode avec `URLSearchParams` **des deux côtés** (registre et page) : l'espace
devient « + », sinon les URL ne se comparent pas.

**Entrée active** (une seule par espace) : l'URL complète (chemin, filtre et ancre), puis le
chemin et le filtre, puis le chemin, puis le préfixe le plus long — la fiche `/problems/12`
active le registre, la fiche `/configuration/staging/3` active « Sas de staging », pas le
registre `/configuration`. Une adresse à filtre ou à ancre ne vaut que pour elle-même
(« Déclarer un incident » n'est pas actif sur une fiche d'incident). Les entrées sont des
`Link` (et non des `NavLink`, qui ne compare que le chemin) ; l'entrée active porte
`aria-current="page"`.

Un module `soon` apparaît grisé, non cliquable, avec le badge « Bientôt ».

### Ajouter un module

1. Créer `src/modules/<processus>/` : un `config.jsx` (voir § Modules décrits par
   configuration) et des pages qui passent cette configuration à `RecordList` et
   `RecordDetail` ; ajouter le client dans `api.js` et le type dans `core/itemTypes.js`.
2. Déclarer ses routes dans `App.jsx`, sous le commentaire du processus.
3. Dans `registry.js`, passer le module à `status: 'active'` et renseigner `href`, `routes`,
   `pages`. Rien d'autre à toucher dans la navigation.
4. Côté backend : [`architecture.md`](architecture.md#3-organisation-du-code--socle-et-modules).
5. Mettre à jour [`produit.md`](produit.md#cartographie-des-processus-itil-et-état).

## Navigation cible

> Consigne pour la conception de l'interface (agent Design compris) : la navigation
> **dérive du [référentiel fonctionnel](processus/readme.md)**. Chaque entrée ci-dessous
> renvoie à la règle qui la justifie ; une entrée 🔜 apparaît dans le menu **quand sa
> règle est implémentée**, jamais avant (pas de page vide). Le registre
> `frontend/src/modules/registry.js` reste la source unique du menu
> ([ADR-0027](../decisions/adr-0027-navigation-en-espaces.md)).

### Principes

- **Des espaces, pas une liste.** Un **rail** de 64 px, toujours visible, porte les espaces :
  **Pilotage**, **Pratiques**, **Projets**, **Conformité**, **Assistance** (dès qu'une
  fonctionnalité assistée est activée) et, au pied, **Réglages**. Un **panneau** de 216 px
  montre l'arbre de l'espace affiché. La liste ne dépasse donc plus l'écran, pour aucun rôle.
- **Ordre du cycle de vie du service** pour les pratiques (incidents → demandes →
  problèmes → changements → configuration → niveaux de service → continuité →
  connaissances → amélioration continue).
- Chaque pratique ouvre sur son **registre** ; les sous-entrées sont les autres **objets**
  de la pratique (§ 3 de son document) et ses **vues** (calendrier, impact). Dans le panneau,
  elles sont **toujours visibles**, en pastilles sous leur module.
- **Projets** = la conduite des projets de la DSI ([gestion de projet](processus/gestion-de-projet.md)) :
  une démarche bornée dans le temps, pas une pratique de service.
- **Conformité** = les **obligations réglementaires** qui ne relèvent pas d'une pratique ITIL
  (évaluations NIS 2, déclarations réglementaires, demain les référentiels importés). Un
  futur module réglementaire y déclare `group: 'compliance'` dans le registre.
- **Réglages** réunit **Mon compte** (tous), **Paramétrage** (le fonctionnement des pratiques :
  catalogues, modèles, périodes, référentiels ; délégable aux gestionnaires) et
  **Administration** (la plateforme elle-même : accès et rôles, sécurité, santé, traçabilité ;
  Admin seul). « Faire » et « régler » ne se côtoient plus.
- **Assistance** réunit les raccourcis des trois fonctionnalités assistées (tri assisté,
  CMDB assistée, serveur MCP) vers des pages qui existent ailleurs : c'est leur vitrine dans
  la navigation, jamais une page vide. La [rédaction assistée](redaction-assistee.md) (F17)
  y a sa section (réglages, Admin) ; ses gestes vivent sur les fiches : encadré « Connaissance » d'un incident
  résolu, « Préparer la revue de l'incident majeur » sur le problème, relecture côte à côte
  pour le seul demandeur ([§ 4](redaction-assistee.md#4-interface)).
- Une **file de travail** (brouillons à publier, CI à vérifier, sas de staging) n'est pas du
  paramétrage : elle reste une sous-entrée de sa pratique, éventuellement réservée par `roles`,
  et porte un **compteur**.
- Une section ou un espace n'apparaît que s'il a **au moins une entrée visible** pour le rôle
  (pas de section vide).
- Ce qui est **propre à un enregistrement** (historique, commentaires, liens, impact) est un
  **onglet de sa fiche**, pas une entrée de menu.

### Règles de la navigation

| Règle | Énoncé | Statut |
|---|---|---|
| NAV-01 | **Rail d'espaces** : marque (lien vers la console), « Aller à », « + Nouveau », puis Pilotage, Reconstruction, Cartographie, Conformité, Pratiques, Projets, Assistance ; au pied, Réglages, la cloche (SOC-21) et le menu du compte. Reconstruction et Cartographie montrent leurs pages à plat, sans le nom d'une pratique au-dessus. Un espace sans entrée visible pour le rôle n'apparaît pas ; l'espace de la page ouverte porte le liseré au dégradé de la marque | ✅ |
| NAV-02 | **Panneau contextuel** : l'arbre de l'espace affiché, sous-entrées toujours visibles, une seule entrée active (`aria-current="page"`). L'espace affiché est celui de la page ouverte, ou celui choisi dans le rail tant qu'il contient la page ouverte ; un clic sur l'espace affiché, ou « Replier le panneau », laisse le rail seul (choix mémorisé dans le navigateur, clé `tafarina-nav-rail`) ; le rail seul montre les entrées d'un espace dans un menu volant, au survol ou au focus | ✅ |
| NAV-03 | **Palette « Aller à »** (Ctrl K, ⌘ K, ou la loupe du rail) : pages du menu visibles pour le rôle et les fonctionnalités, fiches récentes, créations permises ; une référence (`INC-2026-0007`, casse indifférente) ouvre sa fiche par `GET /api/links/resolve`, 404 hors de ses périmètres (PER-08). Flèches, Entrée, Échap ; fenêtre modale (`role="dialog"`, liste `listbox`) | ✅ |
| NAV-04 | **Compteurs des files** : actifs du sas à traiter et propositions ouvertes de la CMDB assistée, à côté de leur entrée, par `GET /api/console/counters` (périmètres gérés seulement), relus en changeant de page au plus une fois par minute ; rien à zéro, rien pour qui ne gère aucun périmètre | ✅ |
| NAV-05 | **« + Nouveau »** : créations courantes permises au rôle (incident, demande, problème, changement, CI, article, amélioration, projet ; évaluation pour les gestionnaires), vers le formulaire du registre par l'adresse `?nouveau=1` ; la pastille « Assisté » marque l'incident quand le tri est activé | ✅ |
| NAV-06 | **Épinglés et récents** dans l'espace Pilotage : « Épingler la page ouverte » (page ou fiche, 8 au plus) ; les 5 dernières fiches ouvertes. Gardés dans le navigateur, par compte (`tafarina-nav-pinned:<compte>`, `tafarina-nav-recent:<compte>`) : le compte qui se connecte ensuite sur le même poste n'en lit rien ; adresses internes seulement, sans échec si le stockage est bloqué | ✅ (une liste par compte, relue au changement de compte, les anciennes listes communes effacées, 2027-01-02) |
| NAV-07 | **Espace Assistance** : une section par fonctionnalité assistée activée, des raccourcis vers des pages existantes (Déclarer un incident, Propositions à décider, Convention de nommage, Mes jetons d'accès ; pour l'Admin, la carte de la fonctionnalité). Ce n'est jamais l'espace de rattachement d'une page | ✅ |
| NAV-08 | **Menu du compte** (avatar au pied du rail) : nom et rôle, Mes préférences, thème clair ou sombre, déconnexion, code source (AGPLv3) ; Échap ou un clic ailleurs le ferme. Le lien « Code source » reste aussi au pied du panneau | ✅ |
| NAV-09 | **Tiroir mobile** (< 1024 px) : les espaces en rangée de boutons, le panneau dessous, puis le compte ; il se ferme en suivant un lien. La barre supérieure garde la loupe (palette), la cloche et la déconnexion | ✅ |

### Pilotage

| Entrée | Visible par | Règle | Statut |
|---|---|---|---|
| Ma console (filtre « Périmètre » dès que l'on en a plusieurs, PER-09) | Tous | [socle § 2](regles-metier.md#2-consoles-par-rôle) | ✅ |
| Reporting : tableau de bord à onglets (synthèse, incidents, demandes, problèmes, changements et projets, conformité, configuration et inventaire ; fonctionnalités assistées pour les gestionnaires, une fonctionnalité activée), période, service, export CSV et PDF | Tous | [REP-01 à REP-70](reporting.md), [SOC-18, SOC-19](regles-metier.md#7-reporting) | ✅ |
| Capacité de reconstruction : opérations en cours, indice et jauge face à l'objectif, santé du dispositif en cinq tuiles, puis trois onglets : pilotage et priorités (matrice et barres cliquables, recherche, simulation, détail par service), évolution sur 12 mois, calculé et déclaré NIS 2 ; relu toutes les 60 secondes | Manager, Admin | [SCM-30 à SCM-37](processus/gestion-de-la-continuite-des-services.md#53-pilotage-de-la-capacité-de-reconstruction) | ✅ (2026-12-21) : indice et objectif, répartition par niveau, priorités, simulation, export CSV, relecture toutes les 60 secondes, évolution sur 12 mois ; opérations en cours, chacune vers sa fiche (2026-12-28) ; preuves, éprouvées depuis 12 mois, tenues dans le RTO cible ou à confirmer, chaque service à confirmer vers sa fiche (2026-12-29) ; périmètres exercés en crise depuis 12 mois, chacun des autres vers son programme annuel (2026-12-29) ; constats sans suite, chaque exercice vers sa fiche, et suites en retard, chaque amélioration vers la sienne (2026-12-29) ; déclaré de la dernière évaluation NIS 2 validée de chaque périmètre, vers sa fiche, et scores de ses thématiques de continuité, de crise et d'exercices (2026-12-30) ; page en trois onglets, tuiles de santé, filtres au clic, détail d'un service, raccourcis de simulation et écart entre calculé et déclaré (2027-01-01) |
| Épinglés et récents | Tous | NAV-06 | ✅ |
| Notifications : **cloche** au pied du rail (barre supérieure en mobile) avec compteur, pas une entrée de menu ; son panneau se ferme par la cloche, par Échap (le focus revient à la cloche) ou par un clic ailleurs, comme les menus du rail (`core/useDismiss.js`) ; `core/components/NotificationBell.jsx`. Les deux cloches du gabarit (rail et barre mobile) partagent une lecture : à l'ouverture, puis chaque minute tant que l'onglet est visible, et au retour sur l'onglet si la dernière date de plus d'une minute ; la dernière cloche démontée (déconnexion), la lecture est oubliée : le compte suivant part d'une cloche vide (#962) | Tous | [SOC-21](regles-metier.md#8-notifications) | ✅ |

### Pratiques

| Pratique | Sous-entrée | Visible par | Règle | Statut |
|---|---|---|---|---|
| [Incidents](processus/gestion-des-incidents.md) | Registre des incidents | Tous | INC-01 | ✅ |
| | Vues prédéfinies du registre, dans le panneau : mes incidents, non pris en charge, SLA en risque, majeurs | Tous | INC-06, INC-24, INC-12 | ✅ |
| [Demandes](processus/gestion-des-demandes.md) | Registre des demandes | Tous | REQ-01 | ✅ |
| | Nouvelle demande **depuis le catalogue** (choix d'un modèle) | Tous | REQ-20 | ✅ |
| | Catalogue de demandes : cartes des modèles proposés avec leurs conditions et « Demander » (la demande s'ouvre, le modèle choisi : un champ de la fiche dans l'adresse préremplit le formulaire), recherche ; « Gérer le catalogue » (gestionnaires) : tableau et formulaire des modèles | Tous ; écriture Manager | REQ-20 | ✅ |
| [Problèmes](processus/gestion-des-problemes.md) | Registre des problèmes : le registre commun (filtres et page dans l'adresse, lignes en liens, « Dont je suis gestionnaire ») ; colonnes priorité, catégorie, gestionnaire, actions avec « dont N en retard » | Tous | PRB-01 | ✅ |
| | Actions correctives (suivi transverse) : chaque action mène à la fiche du problème, onglet des actions, ancrée sur elle (`#action-12`) ; retard écrit « en retard » ; filtre de statut libellé ; 50 actions par page avec le total (`Pager`), un filtre changé repart de la première page (#959) | Tous | PRB-15 | ✅ |
| | Erreurs connues : sous-entrée `/problems?status=Erreur+connue` | Tous | PRB-11 | ✅ |
| [Changements](processus/habilitation-des-changements.md) | Registre des changements | Tous | CHG-01 | ✅ |
| | Calendrier des changements : cinq semaines navigables (`?du=`), en calendrier, en frise ou en liste (`?vue=frise`, `liste`), quatre tuiles et des filtres gardés dans l'adresse (`?filtre=`, `type`, `risque`, `alertes`, `q`), détail d'un changement ; conflits et **périodes de gel** posées sur les jours qu'elles couvrent, changement non urgent dans un gel signalé ; gestion des gels repliée (gestionnaires) | Tous | CHG-08, CHG-09, CHG-25 | ✅ |
| | Modèles de changement standard : « Créer un changement » par modèle proposé (déclaration ouverte en Standard, le modèle choisi : `/changes?nouveau=1&changeType=Standard&standardModelId=…`) ; un modèle suspendu signalé en tête de page, avec « Revoir » pour les gestionnaires | Tous ; écriture Manager | CHG-26, CHG-27 | ✅ |
| [Configuration](processus/gestion-de-la-configuration.md) | Registre des CI (filtre par type) | Tous | CFG-01, CFG-07 | ✅ |
| | Inventaire : portefeuille applicatif et actifs matériels, 50 lignes par page (`Pager`), recherche et tuiles filtrées par l'API (#959), export CSV de la liste filtrée entière, impression de la page affichée ; tuiles de synthèse en boutons à bascule qui ouvrent la liste filtrée (applications à compléter, actifs, fin de support dépassée, garantie expirée) ; « Gouvernance incomplète » écrit dans la ligne, pas seulement sa couleur | Tous | CFG-39 | ✅ |
| | Sas de staging : tuiles-filtres (à traiter, en conflit, inconnus, rapprochés, ignorés, relations proposées), vue filtrée et paginée par l'API (25 lignes, adresse `?view=&page=`), lignes en liens, proposition de la CMDB assistée dans la ligne, décisions par lot (« Rapprocher les correspondances sûres » : rapprochements à 100 % ; « Ignorer la sélection », confirmé) avec progression ; fiche d'un actif avec « Actif suivant → » et la décision à côté de ses preuves (rapprocher du CI proposé, créer le CI pré-rempli, rapprocher d'un autre CI, ignorer, rétablir), la comparaison découvert / CMDB, et ce que la découverte a vu (bannières, interfaces, services, ports en écoute, logiciels filtrables) ; vue Relations proposées (« Héberge », « Se connecte à » : accepter une fois les deux actifs rapprochés, ou écarter) | Manager, Admin | CFG-40 à CFG-42, CFG-49 à CFG-56 | ✅ |
| | CI à vérifier : listes de la console (Mon travail pour le propriétaire, Relances pour le gestionnaire) | Tous (propriétaires), Manager | CFG-15 | ✅ |
| | Agents d'inventaire à suivre : liste de la console (Relances : silencieux depuis plus de 30 jours, ou d'une version antérieure à l'API), vers l'onglet « Agents d'inventaire » | Manager | CFG-62 | ✅ |
| | Cartographie (`/configuration/map`) : carte de la CMDB en trois tiers (orientation verticale ou horizontale, bandes de tiers repliables, clusters d'hébergement repliables), filtres (dont famille de relations et masquage des éléments isolés), recherche incrémentale `1/N` (raccourci `/`), panneau de détail au clic ou à Entrée (chaîne en amont ou en aval, voisins directs, écarts de continuité), simulation d'une ou plusieurs pannes avec distance (`+1`, `+2`), plus court chemin `A → B`, composants critiques lus dans l'API (CAR-14), analyses toujours calculées sur la carte entière et jamais sur la carte réglée (`filterMap` ne sert qu'au dessin), export SVG écrit depuis les positions (`map/exportSvg.js`), zoom sémantique (vue compacte en dézoomant), plein écran, vue en tableau et exports CSV / SVG ; la carte s'ouvre à une échelle lisible (plancher 0,6 : `OPENING` de `map/CmdbFlow.jsx`), quitte à être partielle, avec « Tout voir » et « Vue lisible » dans son coin ; sur téléphone (640 px et moins), les filtres se replient sous un bouton « Filtres (n) », n le nombre de filtres réglés (`.map-filters`, `.map-filters-toggle`) ; chaque brique porte l'icône de son type (`ciIconFor` de `core/components/icons.jsx` : service, application, serveur, base de données, données, réseau, stockage, poste de travail, logiciel, « Autre » à défaut), le type restant écrit ; à 640 px et moins, la vue en tableau s'ouvre d'abord ; carte d'un CI (« Voir sur la carte », onglet « Relations et impact ») ; onglet « Cartographie » de la fiche d'un service ; onglet « Reconstruction » de la fiche d'un CI (fiche, tests de restauration). React Flow, dans un morceau chargé au premier affichage d'une carte ([ADR-0031](../decisions/adr-0031-cartographie-et-resilience.md)) | Tous | [CAR-05 à CAR-11, CAR-15, CAR-17](cartographie-et-resilience.md) | ✅ (2026-12-09 ; simulation d'une panne, CAR-12, écarts de continuité sur la carte d'un service, CAR-13, et onglet « Reconstruction » d'un service, CAR-16 et CAR-18, le même jour ; cartographie interactive enrichie le 2027-01-01) |
| | Ordre de reconstruction (`/configuration/resilience`, onglets `?tab=` : ordre de reconstruction, `critical`, `tests`, `services`) : services à remonter en premier (criticité, puis RTO cible) et vagues du service choisi (`?service=`, #948), composants critiques, tests de restauration à refaire, continuité des services ; tests à refaire aussi dans la console (Mon travail pour le propriétaire, Relances pour le gestionnaire) | Tous | [CAR-13, CAR-14, CAR-17, CAR-18](cartographie-et-resilience.md) | ✅ (2026-12-09) |
| [Niveaux de service](processus/gestion-des-niveaux-de-service.md) | Catalogue des services | Tous | SLM-01 | ✅ |
| | Accords (SLA) | Tous | SLM-02 | ✅ |
| | Respect des SLA (tableau mensuel) : tableau de bord, onglet Conformité, « Respect des SLA, par service » ; disponibilité sur la fiche du SLA | Tous | SLM-20, SLM-21 | ✅ |
| | SLA expirant : liste de la console (Relances, SLA en vigueur dont la fin de validité tombe dans les 30 jours) | Manager | SLM-24 | ✅ |
| [Continuité](processus/gestion-de-la-continuite-des-services.md) | Registre des exercices de reprise et de crise, et des activations réelles ; fiche : services visés, participants, préparation, annulation (création et modification : gestionnaires) | Tous | SCM-01 à SCM-04, SCM-09 | ✅ (2026-12-21), avec les onglets de la fiche : Plan d'exécution (Reprise mesurée, SCM-12), Réalisation (SCM-05), Conduite (SCM-13 à SCM-18, SCM-25, relue toutes les 15 secondes), Constats et clôture (SCM-07, SCM-08) ; activation réelle ouverte depuis la fiche d'un incident majeur (SCM-16) |
| | Programme annuel : exercices prévus, réalisés, annulés, en retard ; services et périmètres à exercer ; natures de scénario jouées ; export CSV | Tous | SCM-10 | ✅ (2026-12-21) |
| | Conduite en direct d'une opération En cours, ouverte depuis sa fiche : étapes par vague, étapes prêtes, en retard, en échec ; reprise projetée de chaque service face à son RTO ; journal ; relue toutes les 15 secondes | Tous (gestes : intervenant, organisateur, responsable du service, Manager) | SCM-13 à SCM-15, SCM-25, SCM-26 | ✅ (2026-12-21) |
| | Préparation : points de préparation du périmètre, leurs preuves et leur revue ; dossier de reconstruction hors ligne | Manager | SCM-41, SCM-42 | ✅ (2026-12-21) |
| | Étapes confiées, exercices à préparer ou en retard, retour d'expérience attendu, services à exercer, preuves à confirmer, durées à revoir : listes de la console (Urgent, Mon travail, Relances) | Tous (intervenant, organisateur, responsable du service, propriétaire du CI), Manager | SCM-21, SCM-22, SCM-37 | ✅ (2026-12-21) |
| [Connaissances](processus/gestion-des-connaissances.md) | Base de connaissances, avec le bloc « Chercher d'abord » (recherche hybride) en tête du registre | Tous | KB-04, RAG-05 | ✅ |
| | Brouillons à publier : bloc « Décisions » de la console (KB-21) ; fiche : onglet **Lecture** (Markdown, KB-10) ; « Cycle de l'article » (soumission, revue, archivage demandé, utilisation) et versions publiées dans la colonne de contexte | Manager, Admin (soumission : tous) | KB-21, KB-10, KB-17 | ✅ (console, fiche) / 🔜 (sous-entrée de menu) |
| [Amélioration continue](processus/amelioration-continue.md) | Registre d'amélioration | Tous | CSI-01 | ✅ |

### Projets

Espace ouvert à **tous les rôles**, repère **turquoise** ; modules déclarés `group: 'projects'`.

| Module | Sous-entrée | Visible par | Règle | Statut |
|---|---|---|---|---|
| [Projets](processus/gestion-de-projet.md) (« Agile, cycle en V, PRINCE2 ») | Registre des projets | Tous | PRJ-01 | ✅ |
| | Vues prédéfinies du registre, dans le panneau : mes projets (`?mine=1`, ceux que je pilote), en cadrage, en cours (`?status=`) | Tous | PRJ-01 | ✅ (2026-12-12) |
| | Portefeuille (`/projects/portfolio`) : projets en cours ou suspendus, avancement moyen, hors tolérance, risques ouverts et critiques ; tableau d'avancement (hors tolérance d'abord), projets par méthode, matrice des risques ; les composants sont ceux de l'onglet « Changements & projets » du reporting | Tous | PRJ-35 | ✅ (2026-12-11) |

Fiche d'un projet : **Informations** (avec la synthèse PRJ-30 à PRJ-33, et le choix des
composants pour un projet hybride), puis un onglet par **composant actif** — Étapes, Phases,
Jalons, Livrables, Backlog, Sprints (et burndown), Tableau, Business case et tolérances,
Risques, Incidents projet — puis **Liens** et **Historique**. Un composant inactif n'a pas
d'onglet (PRJ-03). Le bouton de validation de fin d'étape n'apparaît que sur l'étape
courante (PRJ-21).

### Conformité

Espace ouvert à **tous les rôles**, repère **violet** ; il ne contient que les modules
déclarés `group: 'compliance'` dans le registre.

| Module | Sous-entrée | Visible par | Règle | Statut |
|---|---|---|---|---|
| [Évaluations](processus/conformite-nis2.md) (registre commun des évaluations) | Registre des évaluations (« Évaluations ReCyF (ANSSI) ») ; fiche : Informations · Questionnaire · Synthèse · Liens | Tous | NIS-02, NIS-04, NIS-10 | ✅ |
| [Déclarations réglementaires](processus/declarations-reglementaires.md) (page « Déclarations réglementaires », `/regulatory-notifications`) | Registre (régime, incident, autorité, prochaine échéance en rouge si dépassée) ; fiche : contenu, envois, échéances et contenu envoyé · Liens · Commentaires · Historique | Tous (décisions : Manager) | DRG-01 à DRG-13 | ✅ |

L'encadré « Déclarations réglementaires » et la qualification restent sur la **fiche d'un
incident cyber** (INC-41) : ce sont des éléments de l'incident, pas des entrées de menu. ✅
La console des gestionnaires les reprend dans « Urgent » (incidents à qualifier, échéances
proches ou dépassées).

### Assistance

Espace visible dès qu'une fonctionnalité assistée est activée (OPT-04), repère
**turquoise cerclé** ; une section par fonctionnalité (NAV-07).

| Section | Entrées | Visible par | Règle | Statut |
|---|---|---|---|---|
| Tri assisté des tickets | Déclarer un incident (`/incidents?nouveau=1`, suggestions à la saisie) ; Réglages et mesure (`/admin/features#assisted-ticket-triage`, Admin) | Tous ; Admin | [TRI-01 à TRI-14](tri-assiste-des-tickets.md) | ✅ |
| CMDB assistée | Propositions à décider (`/configuration/assisted`, avec compteur) ; Convention de nommage ; Réglages et mesure (Admin) | Gestionnaires ; Admin | [CMA-01 à CMA-12](cmdb-assistee.md#3-règles) | ✅ |
| Rédaction assistée | Réglages (`/admin/features#assisted-drafting`, Admin) ; les brouillons se demandent depuis les fiches (exercice de continuité : scénario, point de situation, retour d'expérience, `ExerciseDraft` ; incident résolu : encadré « Connaissance » ; problème relié à un incident majeur : revue), `core/components/AssistedDraft.jsx` | Admin ; demandeur | [RED-02, RED-09, RED-13](redaction-assistee.md#3-règles) | ✅ |
| Serveur MCP | Mes jetons d'accès (`/preferences/tokens`) ; Jetons de tous les comptes (`/admin/features#mcp-server`, Admin) | Tous ; Admin | [MCP-03, MCP-09](serveur-mcp.md) | ✅ |

### Mon compte

Section de l'espace Réglages, ouverte à **tous**.

| Entrée | Contenu | Règle | Statut |
|---|---|---|---|
| Préférences (`/preferences`) | Notifications par courriel : aucun, immédiat, résumé quotidien | [SOC-22](regles-metier.md#8-notifications) | ✅ |
| Jetons d'accès (`/preferences/tokens`), le serveur MCP activé ; pastille « Assisté » | Mise en route en trois étapes (créer, configurer avec un exemple prérempli, vérifier par la dernière utilisation), lister, révoquer ; « Copier » qui confirme. « Mes préférences » présente l'accès de l'assistant dans une carte | [MCP-03](serveur-mcp.md) | ✅ |

### Paramétrage

Section de l'espace Réglages, réservée aux **gestionnaires** (rôle de gestionnaire d'un
périmètre, ou Admin). Une entrée par objet de paramétrage, regroupées par pratique dans
l'ordre du cycle de vie ; certains objets se règlent depuis leur pratique (indiqué dans le
tableau).

| Entrée | Visible par | Règle | Statut |
|---|---|---|---|
| Catégories (incidents, problèmes) : boutons en attente pendant une demande (un double-clic n'envoie qu'une demande), suppression confirmée par `confirmAction` | Manager, Admin | [ADM-50 à ADM-53](administration.md) | ✅ |
| Catalogue de demandes (modèles) : menu Demandes, `/requests/catalog` | Manager, Admin | [REQ-20](processus/gestion-des-demandes.md) | ✅ |
| Modèles de changement standard : menu Changements, `/changes/models` | Manager, Admin | [CHG-26](processus/habilitation-des-changements.md) | ✅ |
| Périodes de gel : bloc du calendrier des changements, `/changes/schedule` | Manager, Admin | [CHG-25](processus/habilitation-des-changements.md) | ✅ |
| Import des CI (CSV) : carte « Importer des CI (CSV) » du registre des CI | Admin | [CFG-30](processus/gestion-de-la-configuration.md) | ✅ |
| Continuité : points de préparation (structure tirée du guide de l'ANSSI, source affichée) et seuils | Admin | [SCM-27, SCM-40](processus/gestion-de-la-continuite-des-services.md#54-préparation) | ✅ seuils, criticité exigeant une épreuve et quatre yeux (2026-12-21, `/settings/continuity`) ; ✅ points de préparation (2026-12-21, même page : `components/PreparationPointsSettings`) |
| Découverte du réseau (`/settings/discovery`) : tâches de scan (balayage IP, SNMP, Active Directory, SSH, Proxmox VE, vCenter, WinRM ; cible, port, identifiant, fréquence, fenêtre, lancement, dernier passage ; le gestionnaire ne crée que le balayage IP et l'annuaire sans identifiant, et voit grisés le type, la cible, le port et l'identifiant d'une tâche qui en utilise un, CFG-46), identifiants du coffre (Admin : communautés SNMP v2c, utilisateurs SNMP v3, comptes SSH par mot de passe ou clé, jetons Proxmox, comptes vCenter et Windows ; secret jamais réaffiché), fins de support, clés d'hôte et certificats retenus (acceptation : Admin), constructeurs par préfixe MAC (import OUI : Admin) | Manager, Admin | [CFG-45 à CFG-57](processus/gestion-de-la-configuration.md) | ✅ |
| Heures de service (calendriers) : champs d'ouverture et de fermeture de la fiche du service | Manager, Admin | [SLM-14](processus/gestion-des-niveaux-de-service.md) | ✅ |
| Convention de nommage (`/settings/naming`), la CMDB assistée activée ; pastille « Assisté » | Manager, Admin | [CMA-04](cmdb-assistee.md#3-règles) | ✅ |
| Référentiel NIS 2 (`/settings/nis2`) : version en vigueur (embarquée ou importée), import du texte des exigences, import de la structure en CSV ou XLSX (vérifier, puis enregistrer ; lignes refusées listées), export, retour à la structure embarquée, niveau de chaque exigence | Admin | [NIS-20, NIS-21, NIS-26, NIS-27](processus/conformite-nis2.md#5-règles-de-gestion) | ✅ |

Le **catalogue des services** reste dans la pratique Niveaux de service : c'est un objet de
la pratique, consulté par tous, pas un réglage.

L'onglet du coffre de « Découverte du réseau » reste réservé à l'Admin, comme « Référentiel
NIS 2 ». L'onglet « Agents d'inventaire » (gestionnaires et Admin, CFG-58 à CFG-62 ; l'agent lui-même : [agent d'inventaire](agent-d-inventaire.md)) y crée les jetons
d'enrôlement (affichés une seule fois), suit et révoque les agents, règle la fréquence d'envoi
de chaque périmètre, sans entrée nouvelle.
### Administration

Section de l'espace Réglages, réservée à l'**Admin**. Ses entrées sont rangées sous trois
sous-titres (champ `group` du registre) : **Accès** (Utilisateurs et rôles, Périmètres),
**Plateforme** (Organisation, Fonctionnalités optionnelles, Messagerie et stockage, Index de recherche,
Santé), **Traçabilité et données** (Journal d'audit, Nettoyage des doublons).

| Entrée | Contenu | Règle | Statut |
|---|---|---|---|
| Utilisateurs et rôles (`/admin/users`) | Membres des groupes AD de rôle (annuaire), rôle effectif par périmètre et sa source, dernière connexion ; mapping groupes AD → rôles (lecture) ; affectations « sans accès » | [ADM-10 à ADM-13](administration.md) | ✅ |
| Organisation (`/admin/organisation`) | Carte Identité : nom, nom court, message de la page de connexion, contact du support (courriel, téléphone, lien), logos pour fond clair et pour fond sombre déposés et retirés aussitôt, aperçu de l'en-tête du panneau et de la carte de connexion en clair et en sombre (fonds fixes, quel que soit le thème de la page) ; chaque carte n'envoie que ses champs. Carte Heure : fuseau de l'organisation (nom IANA, liste avec recherche ; motif affiché s'il est introuvable), heure de l'organisation à l'ouverture, calendrier ouvré proposé aux nouveaux services (jours, plage, jours fériés), heure du résumé quotidien ; le fuseau enregistré s'applique aussitôt à l'affichage. appliqués aussitôt à l'affichage (fuseau, en-tête, onglet) | [ORG-01 à ORG-18](organisation.md) | ✅ |
| Fonctionnalités optionnelles (`/admin/features`) | Tri assisté des tickets, CMDB assistée, rédaction assistée, serveur MCP, en **maître-détail** (`.feature-split`) : à gauche la liste (`.feature-nav` : « Prérequis » — le modèle de langage — puis « Fonctionnalités »), chaque entrée avec son état (indisponible, désactivée, activée — l'API dit « Coupée », l'écran « Désactivée », le mot des autres réglages ; badge neutre pour « Désactivée ») et ce qu'il reste à faire (une fonctionnalité activée dont le conteneur est perdu le dit) ; à droite le panneau de l'élément ouvert, que l'adresse porte (`#<clé>`, `#language-model`) — sans adresse visée, le premier élément qui demande une action. Le panneau d'une fonctionnalité porte son nom, son état et le bouton Activer ou Désactiver (confirmation ; indisponible : `aria-disabled`, la raison reliée par `aria-describedby`), un liseré d'état (`.feature-card`), puis, activée, des onglets (`Tabs`) : Vue d'ensemble (ce qu'elle fait, une dépendance par ligne précédée d'une pastille, `.feature-deps`), Réglages, Mesure, Détail technique (conteneur contrôlé, index du tri, lien vers la Santé) ; le serveur MCP : Jetons à la place de Réglages et Mesure ; désactivée ou indisponible : vue d'ensemble et détail technique d'un seul tenant. Une adresse venue de l'Assistance (« Réglages et mesure ») ouvre l'onglet Réglages, un choix dans la liste la vue d'ensemble ; le titre du panneau ouvert reçoit le focus. Réglages et mesure restent montés d'un onglet à l'autre (une saisie en cours n'est pas perdue). Sous 820 px de place (requête de conteneur), la liste passe au-dessus du panneau. Un enregistrement du modèle de langage relit les états. Cases de réglage sur une ligne (`fieldset.field` sans cadre, libellés `.check`) ; une entrée de navigation qui porte `feature` n'apparaît qu'activée (`core/features.js`, lu à la connexion et à l'ouverture de la console) | [OPT-01 à OPT-04](fonctionnalites-optionnelles.md) | ✅ |
| Messagerie et stockage (`/admin/platform`) | SMTP (serveur, chiffrement, compte, expéditeur, adresse de l'interface, courriel d'essai) ; stockage S3 (adresse, bucket, clés, taille maximale, essai de dépôt) ; secrets jamais réaffichés | [ADM-60 à ADM-63](administration.md) | ✅ |
| Santé (`/admin/health`) | En tête, l'état général (`.health-summary` : la phrase nomme les composants hors service ou dégradés, ou dit que tout fonctionne ; date du contrôle ; « Vérifier à nouveau ») ; puis les composants par groupe, un tableau chacun (colonnes alignées d'un groupe à l'autre, en-têtes réservés aux lecteurs d'écran) — Socle (base, annuaire, heure de l'organisation, coffre), Services reliés (embeddings, messagerie, stockage), Tâches de fond, Fonctionnalités optionnelles (conteneurs et fonctionnalités activées, avec le lien vers Fonctionnalités optionnelles, dont chaque panneau renvoie à la Santé), « Autres composants » pour ce qu'aucun groupe ne reconnaît ; dans un groupe, le composant en défaut vient en premier et le titre du groupe porte son état ; la durée ne s'écrit que mesurée ; en pied, la carte de la version déployée (version, commit, environnement, démarrage) | [ADM-20, ADM-21](administration.md) | ✅ |
| Journal d'audit (`/admin/audit`) | Journal global, filtrable par auteur, pratique, action, référence, période ; pages de 100 ; export CSV | [ADM-30, ADM-31](administration.md) | ✅ |
| Nettoyage des doublons (`/admin/duplicates`) | Paires probables côte à côte ; « Conserver … » (fusion confirmée, `DeleteDialog`), « Pas un doublon » | [ADM-40 à ADM-43](administration.md) | ✅ |
| Périmètres | Périmètres (création, renommage, suppression douce, restauration, suppression définitive si rien n'y est rattaché), fiche avec compteurs par pratique et affectations d'utilisateurs ou de groupes AD (Manager, User) | [PER-01 à PER-12](perimetres.md) | ✅ |
| Index de recherche | État du service d'embeddings et de l'index par source, reconstruction ; avis ambre si le service est injoignable | [RAG-08](recherche.md) | ✅ |

Dans l'espace Réglages, un Admin voit Mon compte, Paramétrage et Administration ; un
gestionnaire, Mon compte et Paramétrage ; un User, Mon compte.

### Onglets communs des fiches

Toutes les fiches d'enregistrement partagent la même structure d'onglets, dans cet ordre ;
un onglet sans contenu reste visible avec un état vide explicite.

**Onglets accessibles** (constat 90 de l'audit du 2026-11-30) : toute barre d'onglets passe par
`core/components/Tabs.jsx` (fiche, reporting, catégories, inventaire, découverte du réseau, vues
du sas de staging), selon le motif ARIA « Tabs » : `tablist` nommé, l'onglet choisi relié à son
panneau (`aria-controls`, `tabpanel` nommé par son onglet, `useTabs().panel(id)`), un seul onglet
dans l'ordre de tabulation, flèches gauche et droite en boucle, Début et Fin ; l'onglet atteint
est aussitôt choisi. Une barre d'onglets ne défile jamais en largeur : plus large que sa place,
elle passe à la ligne (`.tabs`), aucun onglet n'est caché et l'anneau de focus reste entier. Le
compte d'un onglet de fiche, comme la pastille d'alertes d'un onglet du tableau de bord, est séparé de son libellé
dans le nom lu (« Liens 6 », « Incidents 3 alerte(s) »). Un choix de période (mesures sur 30 ou 90 jours des fonctionnalités
assistées) n'est pas un onglet : un groupe de boutons à bascule (`aria-pressed`).

**Ce qui presse d'abord, la saisie protégée** (`RecordDetail`, chantier F15, étape 1b) :

- l'onglet Informations montre, **au-dessus du formulaire**, ce qui presse (`urgent(record,
  reload)`) : panne probable, suggestions du tri assisté et déclarations réglementaires sur la
  fiche d'un incident ; propositions de la CMDB assistée sur celle d'un CI ; échéances légales et
  rubriques à compléter sur celle d'une déclaration. Le reste (`children`) vient dessous ;
- **la saisie survit** aux actions des encadrés, qui rechargent la fiche : le formulaire n'est
  recréé qu'en changeant d'enregistrement ; un champ modifié garde la valeur saisie, les autres
  prennent celle de l'enregistrement rechargé. Il reste monté sur les autres onglets, masqué
  par l'attribut `hidden`, que la règle de base `[hidden] { display: none !important; }` de
  `styles.css` fait passer avant la grille de la colonne de contexte ;
- tant qu'une saisie n'est pas enregistrée, « Modifications non enregistrées. » l'annonce, et
  quitter la fiche (lien de l'application, palette « Aller à », déconnexion, fermeture ou
  rechargement de l'onglet) demande confirmation (`core/unsavedGuard.js`) ;
- la garde compte les saisies modifiées (#942) : une boîte d'étape ouverte sur une fiche
  modifiée en fait deux, et fermer la boîte garde la fiche. Une boîte d'étape dont un champ ou
  le motif est commencé ne se ferme plus au clic sur le fond, Échap demande confirmation
  (« Annuler » reste le geste explicite) ; le formulaire de création commencé est gardé de même,
  « ← Retour au registre » compris.

**Une fiche allégée** (chantier F15, étape 1c) :

- **étapes suivantes en boutons** au-dessus du statut (« Passer à : En attente, Résolu »),
  d'après le graphe des transitions et les statuts réservés au gestionnaire : un bouton choisit
  le statut (un second clic le défait), les champs de l'étape paraissent, et « À renseigner pour
  « Résolu » : Résolution, Code de résolution. » dit ce qui manque ; « Enregistrer » reste
  l'action ;
- seuls les champs qui servent s'affichent (`when(form, record)`), leur valeur repart telle
  quelle ;
- les **règles de la pratique** (`config.help`) sont repliées sous l'en-tête ;
- les onglets Liens, Commentaires et Pièces jointes **disent ce qu'ils contiennent** (pastille
  du nombre, relue en changeant d'onglet) ; rien à compter, pas de pastille. Un onglet propre à
  la pratique donne son compte par la même pastille (`count`, ex. Actions correctives d'un
  problème), jamais dans son libellé ;
- l'adresse d'une action corrective (`/problems/4#action-12`) ouvre la fiche du problème sur
  l'onglet des actions, l'action amenée à l'écran et sous le focus.

| Onglet | Contenu | Règle | Statut |
|---|---|---|---|
| Informations | Champs du § 3 en lecture par blocs, « Modifier » par bloc ; actions de transition (§ 4) en boutons nommés par l'étape (« Prendre en charge », « Autoriser »…) dans l'en-tête ; colonne de contexte | § 3 et § 4 de chaque pratique | ✅ |
| Suppression (« ⋯ Plus ») | « Supprimer… » (Admin ; analyse ou action d'un problème : Manager) ; boîte de dialogue `core/components/DeleteDialog.jsx` qui rappelle la référence et liste ce qui part avec, focus sur « Annuler », Échap pour fermer, sauf pendant la suppression (comme le clic sur le fond) ; titre et texte nommés par des identifiants propres à chaque boîte (`useId`) | SOC-14 | ✅ |
| Propositions (Informations) | Fonctionnalité optionnelle activée seulement (OPT-04) : encadré commun des propositions ouvertes (`core/components/Proposals.jsx`), une ligne par champ, accepter (par la modification de la fiche, en-tête `X-Tafarina-Proposal`), corriger, rejeter ; bandeau « Panne probable » de la fiche incident (`OutageBanner`, TRI-07) | OPT-15, TRI-07, TRI-09 | ✅ |
| Propre à la pratique | Analyse de cause racine et Actions correctives (problème), Relations et impact (CI), Accords (SLA) (service), Conflits (changement) | PRB-05, CFG-04, SLM-02, CHG-09 | ✅ |
| Liens | Enregistrements reliés, toutes pratiques ; onglet dédié ; un enregistrement d'un autre périmètre est listé masqué, sans lien ni retrait (PER-08) | SOC-12, PER-08 | ✅ |
| Commentaires | Fil chronologique, public ou note de travail (marquée, invisible du demandeur) ; `core/components/Comments.jsx` | SOC-24 | ✅ |
| Pièces jointes | Liste (nom, taille, auteur, date), téléchargement par lien, dépôt borné en taille et en types, retrait par l'auteur ou un gestionnaire ; avertissement si le stockage n'est pas activé ; `core/components/Attachments.jsx` | SOC-25 | ✅ |
| Historique | Journal d'audit de l'enregistrement (`core/components/History.jsx`) ; un Admin force une transition hors graphe depuis « ⋯ Plus », motif obligatoire, tracé au journal | SOC-20, SOC-05 | ✅ |

Un bouton de transition n'apparaît que si la transition est **permise** depuis le statut
courant (tableau § 4) et **autorisée** pour le rôle (§ 2) ; ses conditions (motif, champ
obligatoire) s'affichent dans une boîte de dialogue avant l'envoi.

### Console

Les blocs à venir de chaque pratique sont listés au § 8 de son document, avec leur groupe
(Urgent, Décisions, Relances, Mon travail). La console garde ses groupes et son ordre
([socle § 2](regles-metier.md#2-consoles-par-rôle)) ; un nouveau bloc rejoint son groupe
sans en créer de nouveau. Une ligne sans fiche mène à une page : `PAGES` de `core/itemTypes.js`
(`continuity-programme`, un périmètre sans exercice de crise, ouvre le programme annuel ;
`continuity-preparation`, des points de préparation à revoir, ouvre la préparation ;
`continuity-offline-kit`, un dossier hors ligne à produire, ouvre sa page).

## Design

Langage visuel à jetons, en CSS natif sans Tailwind
([ADR-0005](../decisions/adr-0005-langage-visuel-a-jetons-en-css-natif.md)), dans sa
**version 2** : sombre par défaut, surfaces en couches, nouvel emblème
([ADR-0021](../decisions/adr-0021-langage-visuel-v2-sombre-et-nouvel-embleme.md)). Tout est
dans `frontend/src/styles.css`.

**Accessibilité de la coque** (audit de design du 2026-12-11) : toute boîte modale — confirmation,
suppression, boîte d'étape, changement de périmètre, palette « Aller à », tiroir de navigation — garde le
focus du clavier (`core/useFocusTrap.js` : Tab et Maj+Tab y tournent en boucle). Deux boîtes l'une sur l'autre (la
palette ouverte pendant une boîte d'étape, une confirmation par-dessus une boîte) : seule celle du dessus tient le
focus, et Échap ne ferme qu'elle (`closesBox`) ; à sa fermeture, celle du dessous reprend. L'onglet du navigateur
porte le titre de la page ouverte, lu dans son `h1` (ou son `data-title` : « Ma console »), devant le nom
de l'organisation (`setPageTitle`, `core/organisation.js`). Le menu « ⋯ Plus » d'une fiche se ferme par
Échap ou par un clic ailleurs. Les boutons de la barre mobile font 44 × 44 px. Quand le système demande
un mouvement réduit (`prefers-reduced-motion`), animations et transitions sont coupées. Un lien **« Aller au contenu »**, premier arrêt de la tabulation et visible au seul foyer, porte le foyer sur le contenu de la page (`main#contenu`, `tabIndex={-1}`), sans repasser par le rail et le panneau (#827). Un formulaire qui s'ouvre à la place de son bouton (reprise d'un service, Conduite d'un exercice) prend le foyer sur son premier champ et le rend au bouton à sa fermeture. Le champ de l'annuaire (`core/components/DirectoryPicker.jsx`) suit le motif ARIA « combobox » : les flèches parcourent les résultats, l'option active est annoncée (`aria-activedescendant`), Entrée la choisit sans envoyer le formulaire, Échap ferme la liste sans fermer la boîte qui le contient ; sous le champ, « Aucun résultat dans l'annuaire » se distingue d'un annuaire injoignable (#941).

**Pages de réglages et de rapport** (audit de design du 2026-12-11) : un badge est réservé à ce qui demande une action
ou atteste un état — une valeur non renseignée s'écrit en gris ; une tuile qui n'apporte pas de filtre ouvre son
onglet sans paraître enfoncée ; une liste vide ne montre qu'un bouton de création, celui de son état vide ; une
longue page à un seul « Enregistrer » le garde collé en bas de l'écran (`.sticky-save`) et ses zones de texte
grandissent avec leur contenu ; une fiche secondaire se lit en `.record-fields` et se saisit sous des libellés
visibles (`form-grid`), comme les fiches des pratiques. Un fichier se choisit par `core/components/FileButton.jsx` (bouton qui
ouvre le champ caché : import du référentiel, import de CI, logos) ; une page à deux cartes de réglages n'a qu'un
« Enregistrer », qui n'envoie que la carte modifiée et le dit (Organisation ; les logos, appliqués au dépôt, le
disent aussi) ; une ligne supprimée se grise par la classe `is-removed`, sans opacité ; le champ de recherche dans
l'annuaire (`DirectoryPicker`) porte toujours un nom (`label`, quand aucun `<label>` ne le désigne) ; le texte
d'aide d'une carte tient en 70 caractères par ligne (`.card-help`).

**Messages et confirmations** (chantier F15, étape 5b) : un message de retour passe par `Notice`
— une erreur en rouge, annoncée tout de suite (`role="alert"`) ; une réussite, un avertissement
ou une information sans couper la lecture (`role="status"`). Un rôle s'affiche par son nom d'écran (`core/roles.js` :
Administrateur, Gestionnaire, Utilisateur), jamais par sa valeur technique seule ; le journal d'audit nomme un champ
comme la fiche (libellés des configurations des pratiques) et écrit une date technique à l'heure de l'organisation. Le sous-titre d'un registre dit ce qu'on y fait (« Déclarez une panne, suivez sa résolution et son SLA. »), sans réciter le référentiel, et son titre est le libellé de son entrée de menu (« Registre des CI », « Accords (SLA) » ; `modules/titres.test.jsx`). Aucun émoji ne tient lieu d'icône : une personne, un groupe, une attente, un gel se dessinent par le jeu de `icons.jsx` (`AssigneeIcon`, `IconClock`, `IconFreeze`, `IconBox`, classe `.inline-icon` au fil du texte), le groupe étant aussi dit aux lecteurs d'écran. Un avis écrit sans ton (`.notice` seule) prend celui d'une
information : il n'y a plus de cadre nu ; le bandeau « Panne probable » d'un incident est au ton d'alerte (`bad`, rouge,
tant que l'incident parent n'est pas majeur ; `warn` ensuite) et ses statuts passent par `StatusBadge`. Une
suppression ou un retrait dans une rangée d'actions est en contour rouge (`btn ghost danger`), jamais au bleu d'une
action ordinaire. Une liste de contenu (sans classe, ou `.small`) garde un retrait de 20 px. Un nombre s'écrit à la française par
`numberFr` (`core/fields.js` : espace des milliers, virgule), y compris les champs `number` d'une fiche ; une case
décochée répète sa question (« Incident majeur : non »). Une liste vide laisse place à l'état vide commun,
`core/components/EmptyState.jsx` : un titre qui dit ce qui manque, une explication, l'action qui en fait sortir (`plain`
dans une carte ou un onglet déjà encadré). Un registre vide montre son titre (`empty` de la configuration, ou
`{ title, text }` ; à défaut, « Aucun enregistrement ») et le bouton de création si le rôle le permet — la barre n'en montre alors pas un second, ni
l'ordre ; un filtre sans résultat dit « Rien ne correspond à ces filtres », avec « Effacer les filtres ». Le catalogue
de demandes vide mène le gestionnaire à « Gérer le catalogue » et chacun à une demande libre. Un champ d'une rangée d'outils porte son
libellé au-dessus de lui (`inline-field`), jamais un simple exemple ; un exemple commence par « Ex. : ». Une action à confirmer passe par
`confirmAction({ title, body, confirmLabel, danger })`, jamais par `window.confirm` : le titre
nomme l'action, le focus va sur « Annuler » et ne sort pas de la boîte, Échap ferme ; liseré rouge pour une action
destructrice, bleu sinon. Une suppression qui emporte d'autres éléments garde `DeleteDialog`. Un retrait d'un clic
(« × » ou « Retirer » : relation de CI, lien, pièce jointe, période de gel, preuve d'une évaluation, action libre d'un
plan d'exercice, logo de l'organisation) se confirme de même, l'élément nommé dans le titre (« Retirer la relation
« dépend de » vers CI-2026-0004 ? », « Retirer le logo clair ? »), bouton rouge (#943, #1078). Un retrait qui ne
modifie qu'un formulaire pas encore enregistré (tâche d'un modèle de demande, responsable d'un point de préparation)
ne se confirme pas : « Enregistrer » reste le geste qui compte.

### Jetons

Définis sur `:root` (thème clair) et redéfinis sur `.dark` (thème sombre, **par défaut**).
**Toute couleur passe par un jeton** défini dans les deux thèmes.

| Famille | Jetons |
|---|---|
| Fonds (couches 0 à 3) | `--bg-app`, `--bg-surface`, `--bg-surface-raised`, `--bg-surface-hover`, `--bg-overlay` ; `--bg-nav` (barre latérale, sombre dans les deux thèmes) |
| Textes | `--text-primary`, `--text-secondary`, `--text-tertiary`, `--text-disabled`, `--text-on-nav` |
| Bordures et focus | `--border-subtle`, `--border-default`, `--border-strong` (bord des champs, ≥ 3:1), `--focus-ring` |
| Accents | `--accent-{blue,teal,emerald,red,amber,violet}` et leur variante `-soft` ; `--on-accent` (texte sur un aplat d'accent) |
| Graphiques | `--chart-series`, `--chart-reference`, `--chart-1` à `--chart-3` |
| Ombres | `--shadow-sm`, `--shadow-md`, `--shadow-lg`, `--glow-focus` |
| Angles | `--radius-xs` 3 · `--radius-sm` 6 · `--radius-md` 10 · `--radius-lg` 14 px |
| Marque (indépendante du thème) | `--brand-navy`, `--brand-navy-deep`, `--brand-blue`, `--brand-teal`, `--brand-gradient`, `--brand-line`, `--focus-line` ; `--mark-wall`, `--mark-base` (le mur et le socle de l'emblème) |
| Typographie | `--font-display` (Geologica), `--font-sans` (IBM Plex Sans), `--font-mono` (IBM Plex Mono) |

Contrastes vérifiés : tous les textes à **4,5:1** au moins sur toutes les surfaces, dans les
deux thèmes ; chaque accent à 4,5:1 sur sa variante `-soft`.

**Alias historiques** — `--ink`, `--muted`, `--line`, `--blue`, `--blue-soft`, `--ok`,
`--warn`, `--danger` sont retirés le 2026-12-12 : leurs usages portent le jeton lui-même
(`--text-secondary`, `--border-default`, `--accent-red`…), et le test de cohérence refuse leur retour.
Une taille de texte en ligne passe par un jeton (`fontSize: 'var(--fs-sm)'`), jamais par un nombre de pixels ;
le nombre de styles en ligne est plafonné, au total et par fichier (`INLINE_TOTAL`, `INLINE_PER_FILE` de
`core/coherence.f15.test.js`), et ce plafond s'abaisse à chaque passe de nettoyage : un style nouveau passe
par une classe. Les utilitaires qui remplacent les styles en ligne les plus courants sont en fin de
`styles.css`, là où ils l'emportent comme le faisaient ces styles : `.secondary` (texte secondaire, distinct de
`.muted`, tertiaire), `.push-right`, `.gap-above`, `.gap-below` (16 px), `.card-hint` (aide sous un intertitre de carte),
`.gap-below-sm` (8 px), `.gap-above-sm` (8 px), `.gap-above-md` et `.gap-below-md` (12 px), `.gap-below-lg` (20 px), `.align-end`, `.page-back` (lien de retour au-dessus d'un titre), `.tab-intro` (introduction d'un onglet
de réglages), `.para-gap` (paragraphe suivi d'un autre), `.flush` (sans marge), `.field-date`, `.field-grow`,
`.text-danger`, `.heading-tight` et `.heading-spaced` (intertitre h3 nu), `label.inline-check` (case à cocher et son
libellé sur une ligne), `.auto-width` (case à cocher d'une colonne « Choisir »), `.text-xs`,
`.form-heading.flush-top` (intertitre de formulaire en tête de bloc), `label.inline-check.regular` (libellé de case
en graisse normale), `.delta.is-up` et `.delta.is-down` (évolution d'un score), `.badge.trailing` (badge qui suit un texte dans une cellule) ; `Notice` accepte `className` pour ses marges ; une valeur propre à un écran passe
par une classe de composant (fiche d'un problème, découverte du réseau, fiche d'un CI, référentiel NIS 2, questionnaire
et synthèse d'une évaluation, fiches d'un article, d'un accord, d'un périmètre, d'un incident et d'une demande,
catalogue de demandes, vue d'ensemble d'un projet, réglages de la plateforme, CMDB assistée, panneau de la carte, modèle
de langage, « Chercher d'abord », actif du sas, fiche d'un changement, tableaux d'un projet, tri assisté, comparaison
d'évaluations, modèles de changement standard, liens et commentaires d'une fiche, pages d'administration et préférences, détail d'un service, sas, import de CI, résilience, inventaire, reconstruction, analyses de cause racine, calendrier des changements, suivi d'une amélioration, composants communs des fiches et des registres, emblème, tableau et burndown d'un projet agile), jamais par un
style en ligne ; seule une valeur calculée y reste (retrait d'un CI selon sa distance dans la vue d'impact, longueur d'une barre,
position d'une info-bulle de graphique, taille d'un logo ou d'une bande de la carte), et le test de cohérence refuse un
style en ligne fait de seuls littéraux. Retirer un style ne retire jamais un autre attribut : rôles, libellés et identifiants se comparent avant et
après. Chaque passe se
vérifie par des captures avant et après sur une pile d'essai, identiques au pixel près. `--navy` est retiré le
2026-12-05 : les intertitres des cartes passent par `.card-title` (`.tight` sous un
intertitre suivi d'une explication) et `.subsection-title` (constat 91).

**Cohérence** (constats 87 et 93, gardée par `core/coherence.f15.test.js`) : un statut
s'affiche par `StatusBadge` (tonalité du module, ou celle des statuts communs quand la page
n'a pas sa configuration), jamais par une classe tirée du libellé ni en texte nu ; une date
par les fonctions de `core/fields.js`, jamais par `toLocaleDateString` en ligne. Elles portent
l'heure de l'organisation ([ORG-11 à ORG-14](organisation.md), ADR-0029), dont le fuseau est lu
au chargement par `core/organisation.js` : un **instant** (création, résolution, journal)
s'affiche dans ce fuseau (`dateFr`, `dateTimeFr`, `timeFr`, `dayMonthFr`, `shortDateFr`,
`longDateFr`, `weekdayFr`), suivi du décalage (« 09:12 UTC+1 ») quand celui du poste diffère ;
une **date du calendrier** (échéance, date de revue, dates de validité) ne se convertit
jamais (`calendarFr`, `calendarShortFr`, `calendarDayMonthFr`, `calendarLongFr` ; `dueDateFr`
pour l'échéance d'une demande, jour saisi ou instant calculé) ; « aujourd'hui » est le jour de
l'organisation (`todayIso`, `dayOf`, `shiftDay`, `startOfDay`) ; un champ « date et heure » se
lit et se saisit à son heure (`toZonedInput`, `fromZonedInput`, et `zoneLabel` à côté du
champ). Le même test refuse hors de `core/fields.js` le jour en UTC
(`new Date().toISOString().slice(0, 10)`) et l'heure du poste (`getHours()`, `getDate()`…).
L'export CSV (`core/pages/reporting/exportCsv.js`) reprend ces fonctions, sans décalage :
l'en-tête d'une colonne d'heures nomme le fuseau (`zoned`).

### Typographie

- **Polices servies par l'application** (`src/assets/fonts`, licences OFL jointes) :
  Geologica (variable) pour les titres, chiffres clés et le nom de la marque, en graisse 500 ;
  IBM Plex Sans pour le texte ; IBM Plex Mono pour les références (`.row-ref`, `.mono`).
  Aucun appel à un service externe : une installation sans Internet garde sa typographie.
- Échelle en jetons sur `:root` : `--fs-2xs` 11,5 · `--fs-xs` 12 · `--fs-sm` 13 ·
  `--fs-base` 15 · `--fs-md` 16 · `--fs-lg` 20 · `--fs-xl` 28 · `--fs-2xl` 32 px ;
  `html` à 16 px (`--fs-md`). **Toute nouvelle taille de police passe par ces jetons**, sans valeur en
  px en dur : le test de cohérence refuse un `font-size` en px dans les feuilles de style (hors déclaration
  des jetons) comme dans les styles en ligne.
- Tailles courantes : cellules, champs, boutons, onglets et menu 15 (`--fs-base`), libellés 13, badges,
  surtitres et en-têtes de colonnes 11,5, graduations des graphiques 11,5, titre de page 32 (28 en mobile),
  chiffres des tuiles et indicateurs 32, sous-titre 16 en `--text-secondary` ; nom de la marque 20 dans le
  menu, 28 sur la page de connexion.

### Emblème

- `BrandMark` (`core/components/icons.jsx`) : un mur que traverse une coche, posé sur un
  socle en L retourné, montant à droite et pied en bas. Le mur est ce qui s'est relevé, la
  coche dit que c'est vérifié ; elle sort du mur par le haut, et c'est un vide : le fond se
  voit au travers. Deux encres, sans dégradé : `--mark-wall` (le mur, `#f2f4f8`) et
  `--mark-base` (le socle, turquoise de la marque) ; sur la carte de connexion en thème
  clair, encres foncées (`#0b1530` et `#00745c`).
- Dessin sur une grille de 48 unités : socle de 7 unités, joints de 3 et 3,5 unités, trait
  de la coche de 5,6 unités. Les fichiers maîtres sont dans `docs/assets/marque/` : emblème
  et logo avec le mot « Tafarina » tracé d'après Geologica, pour fond clair, pour fond
  sombre et en une seule encre.
- Rendu dans la barre latérale (32 px), la barre mobile et la page de connexion, sans tuile
  de fond.
- **Co-marquage** ([ORG-02 à ORG-06](organisation.md), ADR-0029) : un logo d'organisation réglé
  prend la place de l'emblème dans le rail, le tiroir et la barre mobile (version pour fond
  sombre, à défaut la claire) ; son nom passe en tête du panneau, « Tafarina » dessous, et dans
  le titre de l'onglet (« Papeete · Tafarina »). Sans réglage, rien ne change.
- Favicon (`public/favicon.svg`) : un dessin à plat sur 16 unités, pour rester net dans
  l'onglet : le mur marine, la coche claire, le socle turquoise.

### Principes

- **Angles adoucis** par les jetons `--radius-*` : badges et puces 3 px, boutons, champs et
  liens de navigation 6 px, cartes, tableaux et tuiles 10 px, fenêtres modales 14 px.
- **Chargements en squelette** (constat 89 de l'audit du 2026-11-30) : une page, une fiche ou
  une zone qui attend ses données montre `core/components/Loading.jsx` (lignes `.skeleton` de
  largeurs variées, un titre pour une page entière avec `page`), annoncé par `role="status"`,
  `aria-busy` et « Chargement… » pour les seuls lecteurs d'écran ; jamais « Chargement… » en
  texte brut. Le registre commun et le sas de staging gardent leurs lignes de tableau en
  squelette.
- **Barre latérale** ([ADR-0027](../decisions/adr-0027-navigation-en-espaces.md)) sur
  `--bg-nav`, toujours sombre : un **rail** de 64 px et un **panneau** de 216 px (280 px en
  tout). Le rail porte la marque, la loupe de la palette, « + », les espaces (icônes de
  20 px dans des boutons de 44 × 40 px), puis au pied Réglages, la cloche et l'avatar du
  menu du compte. Le panneau porte la marque en texte (« Tafarina », « Gestion des services
  IT »), le titre de l'espace et « Replier le panneau », la liste de l'espace, puis le lien
  *Code source* (AGPLv3). Seule la liste défile.
- **Entrées compactes** (34 px) : icône de 18 px et libellé ; la description du registre
  passe en infobulle. Le lien actif porte un fond bleu à 16 % et un liseré au dégradé de la
  marque ; l'espace de la page ouverte porte le même liseré dans le rail.
- **Sous-entrées en pastilles** (`.nav-chip`, 12,5 px) sous leur module, toujours visibles ;
  la pastille active a un fond bleu et un soulignement bleu.
- **Compteur** (`.nav-count`) : chiffre gras sur fond bleu à 22 %, à droite de l'entrée ;
  **pastille « Assisté »** (`.nav-pill`) : capitales turquoise cerclées, sur l'entrée qu'une
  fonctionnalité assistée activée alimente.
- **Rail seul** (bureau) : panneau replié, choix mémorisé (`localStorage`, clé
  `tafarina-nav-rail` ; confort seulement). Au survol ou au focus d'un espace, un **menu
  volant** (position fixe, jamais rogné) donne son nom, sa description et ses entrées. Les
  menus « + Nouveau » et du compte s'ouvrent de même à droite du rail (`.popover`).
- **Palette** (`.palette`) : fenêtre de 600 px au plus, au tiers haut de l'écran, sur un
  voile `--bg-overlay` ; options groupées (Fiche, Récents, Aller à, Créer) sous un carré.
- **Repères de section** : un **carré** devant le titre —
  bleu pour Pilotage, les pratiques et Mon compte, **turquoise** pour Projets
  (`.nav-section.projects`), **violet** pour Conformité (`.nav-section.compliance`),
  **turquoise cerclé** pour les sections de l'Assistance (`.nav-section.assist`), **creux**
  pour Paramétrage (`.nav-section.settings` : « régler » n'est pas « faire »), **ambre** pour
  Administration (`.nav-section.admin`). Titres de section à 60 % d'opacité, au-dessus de
  4,5:1 sur `--bg-nav`. Le même carré, au ton de la liste, précède le titre des listes de la
  console.
- **Le dégradé de la marque** est réservé au liseré du lien actif et au
  soulignement de l'onglet actif (`--focus-line`) : il n'habille ni boutons ni fonds.
- **Canevas** (`.bg-canvas`) : grille fine de 24 px et lueur bleue en coin, pour éviter un
  fond plat sur les pages peu denses.
- **Badges** de statut, de priorité et de rôle RACI, en casse de phrase ; tableaux cliquables.
- **Accessibilité** : `:focus-visible` en anneau `--focus-ring` de 2 px, décalé de 2 px ;
  `aria-label` sur les boutons-icônes, qui disent ce qu'ils retirent (« Retirer le lien vers
  PRB-2026-0012 »). **Chaque libellé désigne son contrôle** : `htmlFor` et un identifiant tiré
  de `useId` (jamais un identifiant fixe, que deux instances dupliqueraient ; dans une boucle,
  l'index s'ajoute à l'identifiant) ; un champ obligatoire porte `aria-required`, son aide est
  reliée par `aria-describedby` (`RecordForm`). Le titre d'un groupe de contrôles s'écrit
  `<span className="field-label">`, même aspect qu'un libellé. Un fichier se choisit par un
  vrai bouton qui ouvre le champ fichier caché (`Attachments`, import des constructeurs), jamais
  par un `<label>` habillé en bouton. `Accessibilite.test.jsx` refuse tout libellé orphelin
  (`<label>Texte</label>` sans contrôle désigné) dans le code.
- **Impression** (`@media print`, `core/printTheme.js`) : la coque, bornée à la fenêtre à
  l'écran (`.shell` à 100vh, `.main` qui défile), se déroule entièrement — sinon une seule
  hauteur d'écran est imprimée ; impression **toujours en thème clair** (classe `dark` retirée
  à `beforeprint`, rendue à `afterprint`) ; couleurs du contenu conservées
  (`print-color-adjust: exact`) pour que barres, pastilles et badges restent sur le papier.
  Cartes et graphiques ne se coupent pas ; un tableau, et la carte qui le porte, se coupe
  entre deux lignes, son en-tête répété sur chaque feuille, et un titre ne reste pas seul en
  bas de feuille (#828 : le dossier hors ligne d'essai passe de 18 à 11 feuilles A4).
  Imprimée, une page ne garde ni boutons (`.btn`), ni onglets (`role="tablist"`), ni lien
  « Aller au contenu » ; une fiche perd aussi son lien de retour et ses règles de la pratique
  (`.no-print` dans `RecordDetail`). Une colonne `print-only` d'un tableau reste une cellule
  (`display: table-cell`) : le plan d'exécution d'un exercice imprimé porte ainsi trois colonnes
  vides « Début », « Fin », « Issue », à remplir à la main (SCM-12, SCM-18 ; #828, option A).
- **Garde d'erreur** (`core/components/ErrorBoundary.jsx`) : une exception au rendu affiche
  « Cette page n'a pas pu s'afficher » (recharger, retour à la console, détail technique
  replié) au lieu d'une page blanche. Une garde entoure la page ouverte dans `Layout` — la
  navigation reste utilisable, et changer de page la réarme (`key` = chemin) ; une garde
  racine (`main.jsx`) couvre la coque elle-même.
- **Jamais de composant déclaré dans le rendu d'un autre** : React le recrée à chaque
  rendu et la saisie perd le focus (défaut M1 de l'arbre des défaillances). Un sous-composant
  se déclare au niveau du module (ex. `FtaNode` dans `FtaTree.jsx`).

### Console

`core/pages/Console.jsx`, alimentée par `GET /api/console` (contenu par rôle :
[règles métier § 2](regles-metier.md#2-consoles-par-rôle)).

- En-tête : date du jour (calculée à l'affichage) et rôle, « Bonjour, <prénom> », phrase
  propre au rôle.
- Tuiles de synthèse (`.c-tile`) : Urgent, Décisions, Relances, Mon travail ; elles comptent
  les **totaux** ; une tuile mène à son groupe et l'inscrit dans l'adresse (`/#decisions`) : au
  retour d'une fiche, la console rouvre sur ce groupe ; une tuile à zéro s'efface et devient un
  simple résumé (`div`, chiffre en `--text-tertiary`, ≥ 4,5:1), pas un lien désactivé dans l'ordre
  de tabulation, car son groupe n'est pas affiché (constat C4) ; la légende d'Urgent suit le rôle :
  « Mes retards et SLA en risque » pour l'Utilisateur (constat C13). Le sas de
  staging compte ses **actifs** à traiter (à rapprocher ou en conflit), comme le compteur du menu
  (NAV-04), et non ses vues.
- Groupes dans l'ordre de traitement : Urgent, Décisions, Relances, Mon travail, À suivre.
  « À suivre » n'a pas de tuile : quand il n'est pas vide, un lien « À suivre (n) » sous les
  tuiles (`.c-also`) y mène. Le titre d'une ligne, coupé par la largeur, reste entier en infobulle.
- Listes compactes `.c-list` (référence, titre, métadonnées, chevron) ; ton de la liste par
  classe `tone-red`, `tone-blue`, `tone-amber`, `tone-emerald`, `tone-neutral`. La page demande
  **cinq lignes par liste** (`GET /api/console?limit=5`) ; l'en-tête d'une liste donne son
  total, et « Voir les N » recharge la console entière (chantier F15, étape 2b). Entière, chaque
  liste s'arrête à 1 000 lignes côté serveur ; quand la borne joue, la liste le dit (« Les 1 000
  premières sur N : la suite se lit dans le registre », `.c-more.c-capped`) au lieu de proposer
  de la recharger (#823, option B).
- **Pannes probables** du tri assisté dans Urgent et **CMDB assistée : propositions à
  décider** (par tâche) dans Décisions, avec la pastille « Assisté » (`.c-pill`), les
  fonctionnalités activées.
- **Relances** en tableau (`.c-table`) : une ligne par motif (nombre, les plus anciens) ;
  « Voir les N » déplie la liste du motif sous le tableau. Les relances personnelles
  rejoignent Mon travail sous l'intertitre « À relancer moi-même », au ton du groupe.
- Pas de bandeau ni d'émojis ; état vide « Tout est à jour », avec les gestes de départ :
  déclarer un incident (pastille « Assisté » si le tri est activé), faire une demande depuis le
  catalogue, chercher une solution, et le serveur MCP s'il est activé.

### Page de connexion

- Le panneau de marque (gauche) ne liste pas les modules. De
  haut en bas : marque, « Gestion des services IT de la DSI », titre « Piloter le service IT, de
  l'incident à l'amélioration. », explication du nom, puis « Ce que vous y faites » : quatre blocs de
  fonctionnalités (constante `FEATURES` de `Login.jsx`) : en tête les trois fonctionnalités
  assistées, que l'Admin active (tri assisté des tickets, CMDB assistée, serveur MCP ;
  [fonctionnalités optionnelles](fonctionnalites-optionnelles.md)), puis la console par rôle.
  Pas plus de quatre : au-delà, la page défile à 1024×768.
- Message et blocs forment un seul ensemble centré verticalement : aucun défilement de
  1024×768 à 1920×1080 ; contraste ≥ 8:1 pour tous les textes du panneau.
- **Un bloc de fonctionnalité correspond à une fonctionnalité réelle** : le mettre à jour
  quand une fonctionnalité change (ex. « Cibles SLA » tant que l'atteinte des SLA n'est pas
  mesurée, chantier F1).
- **Organisation** ([ORG-03 à ORG-06](organisation.md)) : réglée par l'Admin, elle s'affiche en
  tête de la carte de connexion (logo du thème actif, nom, « avec Tafarina », message en texte
  brut), et son contact du support sous le bouton ; le panneau de marque et ses quatre blocs
  ne changent pas, le lien « Code source · AGPLv3 » reste (ORG-04).

### Thème clair / sombre

- Le thème est une classe `dark` sur `<html>`.
- Il est posé **avant le premier rendu** par un script en tête d'`index.html` : **sombre par
  défaut**, sauf si l'utilisateur a choisi le mode clair (`localStorage`, clé
  `tafarina-theme`) — [ADR-0021](../decisions/adr-0021-langage-visuel-v2-sombre-et-nouvel-embleme.md).
  Décidé dans React, il ferait flasher l'écran au chargement.
- `ThemeToggle` ne fait que basculer la classe et enregistrer le choix ; si le stockage est
  indisponible (navigation privée), le thème reste en mémoire pour la session.

### Responsive

| Largeur | Comportement |
|---|---|
| ≥ 1024 px | rail et panneau fixes (panneau repliable) ; page de connexion avec panneau de marque |
| < 1024 px | barre latérale remplacée par une barre supérieure (menu, loupe, cloche, déconnexion) et un **tiroir** : espaces en boutons, panneau dessous (NAV-09) ; connexion compacte |
| ≤ 640 px | grilles sur une colonne ; **une carte par ligne** pour les tableaux qui portent la classe `cards` (les onze registres, les actions correctives, les propositions de la CMDB assistée), les autres tableaux défilent horizontalement ; le menu « Plus » d'une fiche s'ouvre sur la largeur de la barre d'actions |

La page elle-même ne défile jamais de côté : un cadre qui défile en largeur (`.table-wrap`, `.table-scroll`,
`.c-table`, et le tableau lui-même à 640 px et moins) est `position: relative`, pour encadrer aussi ses éléments
positionnés (le `.sr-only` d'un en-tête de colonne) ; une grille `auto-fit` borne sa colonne par
`min(<largeur>, 100%)`. Vérifié le 2026-12-11 sur 51 pages et formulaires, à 390 px et à 820 px de large.

**Colonnes repliées** (décision du mainteneur du 2026-12-12, issue 591) : une colonne déclarée `fold` dans la
configuration d'un registre est secondaire. Quand le cadre du tableau fait 860 px ou moins (fenêtre de 1 024 px avec le
panneau ouvert : 664 px), elle quitte les colonnes et se lit sous le titre de la ligne, en ligne grise : rien n'est
masqué, et le statut reste à l'écran. Restent en colonnes ce qui dit l'urgence (priorité, SLA, échéance, revue) ; se
replient ce qui dit qui et quoi (service, assigné, catégorie, propriétaire, méthode…). La mesure est celle du cadre
(requête de conteneur), pas de la fenêtre : panneau replié, les colonnes reviennent. Sous 640 px, la carte par ligne
reprend chaque valeur à sa place.

**Carte par ligne** (audit de design du 2026-12-11, décision du mainteneur) : sous 640 px, un tableau `table.cards`
montre chaque ligne en carte au lieu de défiler de côté. `data-label="<colonne>"` sur une cellule écrit le nom de la
colonne au-dessus de sa valeur ; `data-cell` la place : `ref` et `status` sur la première ligne de la carte, `title`,
`wide` et `actions` sur toute la largeur, les autres cellules par deux. L'en-tête du tableau reste dans la page pour
les lecteurs d'écran. Un nouveau tableau de registre ou de file de décision adopte ce motif ; les boutons d'une ligne
vont dans la cellule `actions`.

**Tableau commun** (`core/components/DataTable.jsx`, constat A22 du même audit) : une liste s'écrit par ses colonnes
(`{ h, v, cell?, label?, hidden? }`) et ses lignes, plus par un `<table>` à la main. Le composant écrit les en-têtes
de colonne (`scope="col"`), un en-tête d'actions réservé aux lecteurs d'écran (`hidden`), « — » pour une valeur vide,
la phrase d'une liste vide (`empty`), le cadre qui défile en largeur et la carte par ligne sous 640 px (la première
colonne est le titre de la carte si aucune ne l'est). Il porte aussi le chargement (`busy` : `aria-busy` et des lignes
d'attente), la cellule qui nomme la ligne (`rowHeader`) et un cadre propre (`wrap="c-table"`). Avec `onRowClick`, un
clic sur la ligne hors de ses liens, boutons et champs fait une action, que la ligne offre aussi au clavier par un bouton. Dans la carte, le
titre ouvre la carte, ou vient sous la référence et le statut quand la ligne en porte. Premier lot migré le 2026-12-11 : les tableaux du reporting,
les onglets Liens et Historique des fiches, l'inventaire, la résilience, les modèles de changement standard, les
périmètres, les utilisateurs, la santé, le journal d'audit, l'index de recherche, les jetons d'accès ; deuxième lot
le même jour : les mesures des fonctionnalités assistées, l'état des fonctionnalités optionnelles, le calendrier des
changements, les écarts d'une évaluation, les composants d'un projet, le plan de reconstruction d'un service, le
respect mensuel d'un accord, les déclarations d'un incident ; troisième lot le 2026-12-12 : la carte de la CMDB en
tableau, le catalogue de demandes, les tâches d'une demande, les accords d'un service, les tests de restauration d'un
CI, les affectations d'un périmètre ; puis le registre commun (les onze registres) et les relances de la console.
Dernier lot le même jour : les actions
correctives, le sas de staging (actifs et relations proposées), la CMDB assistée (analyses et propositions), la
découverte du réseau (tâches, identifiants, fins de support, clés et certificats, jetons et agents), les réglages
NIS 2, les appels du modèle de langage, la comparaison des exigences, la fiche d'un actif du sas, les données d'un
graphique et deux listes sans en-tête visible (`headless`) ; une case « tout sélectionner » passe par `head`. Restent
écrits à la main, parce que chaque ligne y est un composant qui se modifie sur place : le questionnaire d'une
évaluation, les scores d'une comparaison, les catégories. La comparaison de deux évaluations
n'affiche d'abord que les scores qui ont bougé (« Écarts seulement », coché par défaut ; le nombre de lignes masquées
est dit, avec « Tout afficher ») et un objectif déplie ses thématiques ; la synthèse range « Par pilier » au-dessus
de « Par objectif de sécurité », chacun sur deux colonnes de barres (`.bars-2`). Un tableau
nouveau passe par lui ; les tableaux à structure propre (questionnaire, comparaison d'évaluations, calendrier,
lignes modifiables sur place) restent écrits à la main tant qu'ils ne sont pas repris.

## Session côté navigateur

- Le **jeton** n'est jamais accessible au frontend : l'API le pose dans un cookie `HttpOnly`
  (S5, [ADR-0018](../decisions/adr-0018-jeton-en-cookie-httponly-et-csp.md)). Le navigateur ne
  garde que le **profil affiché** (`user`, non secret) en `sessionStorage` ; un nouvel onglet
  ou un rechargement retrouve la session par `GET /api/auth/me` (`Private` dans `App.jsx`).
- Chaque requête (`api.js`) porte l'en-tête `X-Tafarina: 1`, exigé par l'API sur toute
  modification (protection CSRF).
- Déconnexion : `POST /api/auth/logout` (cookie effacé), puis profil oublié. `clearSession()` (déconnexion, session
  expirée) oublie aussi ce que la page garde d'un compte au-delà d'un composant, puisque la connexion suivante dans le
  même onglet ne recharge pas la page : la liste « Mes périmètres » (`usePerimeters`) et les compteurs des files
  (`useNavCounters`, NAV-04) s'inscrivent dans `core/sessionEnd.js`, et une réponse demandée avant la déconnexion n'est
  ni gardée ni affichée. Un cache nouveau du même genre s'y inscrit ; la cloche oublie sa lecture au démontage (#962).
- **Modifications simultanées** (#933) : `records(path).get` garde la version de la fiche (en-tête `ETag`) et
  `update` (comme `applyProposal`) la renvoie en `If-Match` ; la version rendue par la modification remplace la
  précédente. Si un autre a modifié la fiche entre-temps, l'API refuse (409, « … a été modifié depuis votre lecture :
  rechargez la fiche, puis reprenez votre saisie. ») et la saisie reste dans le formulaire. Une écriture par une route
  de la fiche (`/{id}/…` : action, approbation, requalification) oublie la version, faute de la recevoir : la
  modification suivante part sans `If-Match` jusqu'à la prochaine lecture.
- Une réponse **403** ou **404** sans message de l'API se dit en clair : « Accès réservé : votre
  rôle ne permet pas d'ouvrir cette page ou de faire cette action. », « Introuvable : cette fiche
  ou cette page n'existe pas, ou plus. » ; un message de l'API l'emporte. La page d'une
  fonctionnalité optionnelle coupée (CMDB assistée, convention de nommage) passe par
  `FeatureGate` : elle dit que la fonctionnalité n'est pas activée, et à l'Admin où l'activer,
  sans appeler l'API (OPT-04).
- Une réponse **401** de l'API (session expirée) oublie le profil et renvoie vers `/login?next=…` ;
  une page protégée ouverte sans session aussi (`Private`). Après la connexion, la page demandée
  s'ouvre (`safeNext` : un chemin interne seulement, jamais une autre origine ni `/login` ;
  sinon la console). L'échec de connexion est annoncé (`role="alert"`).
- La CSP de `nginx.conf` autorise le script de thème en ligne d'`index.html` par son empreinte
  SHA-256 : modifier ce script impose de mettre l'empreinte à jour (`src/security/csp.test.js`
  le vérifie).
- Implications de sécurité : [`securite.md`](securite.md).
