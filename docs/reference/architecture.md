# 🏗️ Architecture

> Comment Tafarina est construit : containers, socle et modules, authentification, API.

<sub>[← Documentation](../readme.md) · [Produit](produit.md) · [Règles métier](regles-metier.md) · [Architecture](architecture.md) · [Base de données](base-de-donnees.md) · [Frontend](frontend.md) · [Exploitation](exploitation.md) · [Sécurité](securite.md) · [Glossaire](glossaire.md)</sub>

## 1. Vue d'ensemble

```mermaid
flowchart LR
    U(["Navigateur<br/>React"]) -- HTTP --> W["web<br/>nginx"]
    MO(["Tafarina Mobile<br/>iOS · Android"]) -- "HTTPS, Bearer" --> W
    W -- "/api/" --> A["api<br/>ASP.NET Core 11"]
    W -. "/mcp, facultatif" .-> MC["mcp<br/>serveur MCP"]
    MC -. "jeton de l'utilisateur" .-> A
    F["features<br/>tri, CMDB assistée"] -. "port interne 8081, facultatif" .-> A
    A -- "EF Core" --> D[("db<br/>PostgreSQL 16 · pgvector")]
    A -- "LDAP(S) 389/636" --> AD[["Active Directory<br/>on-prem"]]
    A -. "HTTP 11434, facultatif" .-> E["embeddings<br/>Ollama · bge-m3"]
    A -. "S3, facultatif" .-> G["garage<br/>pièces jointes"]
    AG(["Agent d'inventaire<br/>postes Windows · Linux"]) -. "HTTPS sortant, /api/agent/, facultatif" .-> W
```

Quatre containers de base, orchestrés par `docker-compose.yml` : **web** (nginx sert le build React et proxifie `/api/` vers l'API), **api** (ASP.NET Core 11), **db** (PostgreSQL 16 avec l'extension pgvector, [ADR-0022](../decisions/adr-0022-pgvector-similarite-dans-postgresql.md), volume persistant `pgdata`) et **embeddings** (Ollama, modèle `bge-m3`, réseau interne seulement), facultatif : sans lui, la recherche reste lexicale ([recherche](recherche.md), [ADR-0013](../decisions/adr-0013-recherche-hybride-service-embeddings-separe.md)). Trois autres ne démarrent qu'avec leur profil : **garage** (`pieces-jointes`, stockage compatible S3 des pièces jointes, [ADR-0020](../decisions/adr-0020-pieces-jointes-s3-et-smtp-configurables.md)), **features** (`fonctionnalites`, tri assisté et CMDB assistée, qui n'appelle que le port interne de l'API) et **mcp** (`mcp`, serveur MCP en lecture seule, relayé par nginx sur `/mcp`) ([fonctionnalités optionnelles](fonctionnalites-optionnelles.md)).

Deux clients utilisent l'API : l'interface web, par le cookie de session, et l'application
mobile [Tafarina Mobile](https://github.com/tafarina-project/tafarina-mobile) (iOS et Android, Expo,
dépôt à part), qui demande le jeton à la connexion et l'envoie en `Authorization: Bearer`
(§ 4). Le mobile ne porte aucune règle de gestion : l'API reste seule juge des sessions, des
droits et des données.

Hors des containers, l'**[agent d'inventaire](agent-d-inventaire.md)** (`agent/SAloha.Agent`,
[ADR-0026](../decisions/adr-0026-agent-d-inventaire-nomade.md)) est un service installé sur
les postes Windows et Linux de l'organisation : il s'enrôle par un jeton de périmètre, puis
dépose l'inventaire du poste par `POST /api/agent/report`, en HTTPS sortant, sur le réseau de
l'organisation ; le rapport entre au sas de staging comme les autres actifs découverts.

## 2. Stack

| Couche | Choix | Notes |
|---|---|---|
| Frontend | React 19 + Vite 8, react-router 7 | Build statique servi par nginx ; aucune dépendance UI lourde (CSS natif à jetons, voir [frontend.md](frontend.md)) ; React Flow (`@xyflow/react`) pour les seules cartes de la CMDB, dans un morceau chargé au premier affichage d'une carte ([ADR-0031](../decisions/adr-0031-cartographie-et-resilience.md)) |
| Backend | ASP.NET Core 11 Web API (.NET 11, maintenu jusqu'en novembre 2028) | Controllers REST, Swagger exposé sur `/swagger` (Swashbuckle 11, OpenAPI 3) |
| ORM | Entity Framework Core 11 (11.0.1) | Provider Npgsql ; schéma par migrations EF, appliquées au démarrage ([ADR-0008](../decisions/adr-0008-migrations-ef.md)) |
| Base | PostgreSQL 16 (provider Npgsql EF 11.0.0) | Remplaçable par SQL Server (provider EF + image du compose) |
| Annuaire | Novell.Directory.Ldap.NETStandard 4 (API asynchrone) | Bind de service pour la recherche, bind utilisateur pour l'authentification ; référents AD ignorés, y compris dans la liste des membres des groupes de rôle (ADM-10) et la synchronisation de la découverte ; annuaire injoignable (serveur absent, compte de service refusé, délai `Ldap:TimeoutSeconds` dépassé) : 503 « Annuaire injoignable » à la connexion et à la recherche, jamais « identifiants invalides » (R6, R7) |
| Découverte SNMP | Lextm.SharpSnmpLib 12.5 (licence MIT) | Codage des messages SNMP v2c et v3 et sécurité USM (authentification, chiffrement) ; envoi et attente des réponses bornés par un délai, dans `SnmpSession` (CFG-51) |
| Inventaire SSH | SSH.NET 2026.0 (licence MIT) | Connexion par mot de passe ou clé privée, vérification de la clé d'hôte avant l'authentification (CFG-53), script d'inventaire en lecture seule (CFG-52) |
| Inventaire WinRM | WS-Management (DSP0226) écrit dans `WsManClient`, `HttpClient` et NTLM géré de .NET | Énumération des classes CIM (Enumerate, Pull) sur HTTPS ; aucune bibliothèque GSSAPI requise dans l'image (CFG-57) |
| Auth API | JWT Bearer (HS256, JwtBearer 11.0.1) | Claims : name, displayName, role, `adgroup` (un par groupe AD direct, SOC-10) ; expiration paramétrable |

Observabilité ([ADR-0017](../decisions/adr-0017-observabilite-journal-json-et-opentelemetry.md)) : journal JSON
hors développement, en-tête `traceparent` sur chaque réponse, traces et métriques
OpenTelemetry exportées en OTLP si un collecteur est configuré (`Core/Observability/Telemetry.cs`,
`ActivitySource` et `Meter` « SAloha »).

## 3. Organisation du code : socle et modules

Tafarina est une **plateforme modulaire** : un **socle** (*Core*) transverse à tous les processus ITIL, et un **module** par processus. Les dix modules du registre sont implémentés (huit pratiques ITIL, Projets, Conformité NIS 2), tous sur un socle commun d'enregistrement (`Record`, `RecordController` ; les problèmes y sont passés le 2026-10-12, leurs analyses et actions restent des contrôleurs propres) (voir [produit.md](produit.md) et [ADR-0007](../decisions/adr-0007-pratiques-itil4-et-socle-commun-des-processus.md)).

```
backend/                              # projet SAloha.Api (namespace SAloha.Api.*)
├── Program.cs                        # DI, JWT, policies, CORS, migrations au démarrage
├── Core/                             # socle — ne dépend d'aucun module
│   ├── Administration/               # AdminController (utilisateurs, santé, journal d'audit global), Duplicates (doublons, ADM-40 à ADM-42), LastLogin, Heartbeats
│   ├── Attachments/                  # Attachment, AttachmentsController (pièces jointes, stockage S3, SOC-25)
│   ├── Audit/                        # AuditEntry, AuditInterceptor (journal SOC-20), AuditController, ForcedTransition
│   ├── Auth/                         # AuthController, LdapService (aussi IUserDirectory : rôle d'un autre compte, INC-13), TokenService, AuthDtos
│   ├── Data/                         # AppDbContext, References (XXX-AAAA-NNNN), DatabaseSchema + Migrations/
│   ├── Comments/                     # Comment, CommentsController (fil de commentaires, SOC-24)
│   ├── Directory/                    # DirectoryController, DirectoryEntry (recherche AD)
│   ├── Features/                     # fonctionnalités optionnelles (ADR-0023) : FeatureCatalog, FeatureGate et [RequiresFeature], ContainerProbe, FeaturesClient (appels vers le conteneur, OPT-16), FeatureStatus, FeaturesController ; port interne et jeton du conteneur (InternalContract), fil d'événements (FeatureEvents), propositions (Proposals, InternalProposalsController)
│   ├── Itil/                         # Priority (matrice impact × urgence → P1–P4)
│   ├── Links/                        # ItemLink, registre ItemLinks, LinksController (liens inter-processus)
│   ├── Notifications/                # Notification, NotificationRead, Notifier (émission), DatedEvents (événements datés), NotificationsController (SOC-21)
│   ├── Organisation/                 # OrganisationSettings, OrganisationLogo, LogoImage (signature PNG/WebP), OrganisationClock (heure de l'organisation, UtcClock), OrganisationController (ADR-0029)
│   ├── Observability/                # DatabaseReady (sonde `/health/ready`), Telemetry
│   ├── Perimeters/                   # Perimeter, PerimeterAssignment, PerimeterAccess (rôle effectif), PerimetersController (ADR-0014)
│   ├── Pilotage/                     # ConsoleController, ReportsController, DashboardController (vues transverses)
│   ├── Platform/                     # PlatformSettings, PlatformSettingsController (messagerie et stockage), MailSender, ObjectStorage
│   ├── Search/                       # SearchController, HybridSearch, SearchIndexer, IndexQueue, Chunker, EmbeddingClient (recherche hybride)
│   └── Records/                      # Record (entité de base), RecordController<T,TDto>, Allowed, Dates
└── Modules/
    ├── ProblemManagement/            # Gestion des problèmes : Problems, Analyses, Actions
    ├── IncidentManagement/           # Gestion des incidents : Incidents
    ├── ServiceRequestManagement/     # Gestion des demandes de service : ServiceRequests
    ├── ChangeEnablement/             # Habilitation des changements : Changes (+ calendrier)
    ├── ServiceConfigurationManagement/ # Configuration des services : ConfigurationItems (+ relations), découverte (Discovery/ : collecteurs, sas de staging, coffre)
    ├── ServiceLevelManagement/       # Niveaux de service : Services, Agreements
    ├── KnowledgeManagement/          # Connaissances : Knowledge
    ├── ContinualImprovement/         # Amélioration continue : Improvements
    ├── ComplianceAssessment/         # Conformité NIS 2 : Assessments, référentiel
    └── ProjectManagement/            # Projets : Projects et ses composants (phases, sprints, éléments de travail…)
        # chaque module : Controllers/ et Models/ (Entities.cs : entités et DTO d'entrée ; Views.cs : DTO de réponse)
        # lectures internes d'une pratique pour le conteneur features : Controllers/Internal*Controller.cs (OPT-13)

features/SAloha.Features/             # conteneur features, hors de l'API (ADR-0023), sans accès à la base
├── AssistedCmdb/                     # CMDB assistée : AssistedCmdb (analyse → lots → propositions, comptes rendus), CmdbTasks (consignes, schémas, entrée, lecture)
├── AssistedDrafting/                 # rédaction assistée : AssistedDrafting (demande → sources → brouillon, comptes rendus), DraftingSources (RED-05), DraftingTasks (consignes, schémas, RED-08), Facts (RED-07)
├── Host/                             # ContainerHost (jeton, /health), ApiClient (port interne de l'API), EventLoop (fil, une file par fonctionnalité), EmbeddingClient
├── LanguageModel/                    # connecteur du modèle de langage (OPT-21 à OPT-28) : LanguageModelClient, ModelGate (une requête à la fois, priorité aux demandes), Pseudonymizer (jetons), SchemaCheck (sortie), LanguageModelEssay (essai, OPT-26)
└── TicketTriage/                     # tri assisté des tickets : TicketTriage (fil → propositions, pannes), TriageRules (vote, impact, motifs), OpenIncidents (index des ouverts, corrélation)

features/SAloha.Mcp/                  # conteneur mcp, serveur MCP en lecture seule (ADR-0024) : ni base, ni secret, ni port interne
├── McpHost.cs                        # /health, puis sur /mcp : origine (403), limite par jeton (429), jeton reconnu par l'API (404, 401, 503)
├── PublicApi.cs                      # routes publiques de lecture de l'API, avec le jeton de l'utilisateur (MCP-02)
├── ReadTools.cs                      # les huit outils (MCP-05, dont service_map, CAR-21, et reconstruction_capacity, SCM-52) et leur ligne de journal (MCP-09)
└── Shaper.cs                         # champs saisis sous « userEntered » (MCP-07), listes et textes coupés (MCP-08)

agent/                                # agent d'inventaire (CFG-63, ADR-0026), installé sur les postes : voir agent-d-inventaire.md
├── SAloha.Agent/                     # exécutable autonome : AgentWorker (service), AgentRunner (cycle), AgentApi (HTTPS), AgentConfig, IdentityStore, Schedule
│   └── Inventory/                    # collecte : Inventory (nom, interfaces), LinuxInventory, WindowsInventory, Smbios
├── install/                          # linux/ (install.sh, unité systemd, règle tmpfiles), windows/ (install.ps1)
└── README.md                         # joint aux archives publiées avec chaque release (scripts/publier-agent.sh, workflow agent.yml, CFG-64)
```

### Socle commun des processus (`Core/Records`)

Les processus autres que les problèmes héritent d'un même socle :

- **`Record`** — classe de base non mappée (une table par processus) : `Id`, `Reference`,
  `Title`, `Description`, `Status`, responsable AD (`OwnerType`, `OwnerId`,
  `OwnerDisplayName`), traçabilité (`CreatedBy`, `CreatedAt`, `UpdatedAt`).
- **`RecordController<T, TDto, TView>`** — API CRUD commune ; `TView` est la réponse (DTO, `View(e)`), jamais l'entité ([ADR-0016](../decisions/adr-0016-reponses-de-l-api-en-dto.md)) ; un convertisseur JSON (`Core/Data/EntityGuard.cs`) refuse toute entité EF dans une réponse ou une requête, et `OpenApiTests` fige les champs des vues (`tests/SAloha.Api.Tests/openapi-reponses.json`) : liste (`status`, `q`, `owner=me` ; `page` et `size`, 25 par défaut et 200 au plus, rendent une page et son total dans l'en-tête `X-Total-Count`, sans `page`, au plus 1 000 lignes et le même total ([SOC-11](regles-metier.md)) ; `sort` choisit l'ordre — `reference`, `status` (ordre du cycle de vie), `priority` pour les incidents et les problèmes, `dueDate` pour les demandes et les améliorations, préfixe `-` pour l'ordre décroissant, une date absente en dernier ; sans `sort` ou avec une clé inconnue, du plus récent au plus ancien ; filtres propres à une pratique : `Filter`, et `MemoryFilter` pour un état calculé, appliqué avant la page),
  détail, création avec référence (`References.CreateAsync`), modification avec contrôle
  du statut, suppression (Admin, liens compris). Un module ne déclare que son préfixe,
  ses statuts et ses règles : `Transitions` (graphe des transitions permises, SOC-05,
  servi par `GET …/transitions` ; refus 400 « Transition de A vers B non permise » avec les
  statuts accessibles), `Apply` (champs et valeurs fermées), `RequiresManager`
  (statuts réservés — `IsManager` vaut sur le périmètre de l'enregistrement, PER-06), `CheckStatus` (conditions du statut, vérifiées à chaque
  enregistrement), `OnStatusChanged` (horodatages), `ConflictAsync` (doublon interdit,
  refus 409 : nom de CI unique par environnement), `StatusAfterEdit` (statut auquel
  la modification d'un non-gestionnaire ramène l'enregistrement), `RequiresManager(from, to)` (statut réservé selon le statut d'origine : réactiver un article archivé), `InitialStatus`, `ManagerOnly`
  (référentiels), `CanCreate` et `CanEdit` (droit de créer, de modifier un enregistrement
  d'après ses valeurs enregistrées : un projet se modifie par son chef de projet ; par défaut
  `ManagerOnly`), `OnNotify` (événements notifiés de la pratique, SOC-21 ; l'affectation au responsable est notifiée par le socle), `OnCreatedAsync` (objets dépendants créés après l'enregistrement : phases
  proposées d'un projet), `BeforeSaveAsync` (valeurs calculées qui interrogent la base, juste
  avant l'enregistrement : échéance SLA d'un incident, INC-21), `Filter`/`Search`/`WithDetails`, `ListItems` (colonnes du registre).
  Les longueurs `[MaxLength]` sont contrôlées avant l'enregistrement (`Lengths`).
- **`References.CreateAsync`** — référence annuelle `XXX-AAAA-NNNN` (plus grand numéro + 1,
  nouvelle tentative sur collision de l'index unique) ; utilisée aussi par les problèmes.
- **Propositions des fonctionnalités optionnelles** ([OPT-15](fonctionnalites-optionnelles.md#3-contrat-entre-lapi-et-le-conteneur-des-fonctionnalités)) — chaque
  registre sert `GET …/{id}/proposals` et `POST …/{id}/proposals/{proposition}/reject` ; un `PUT`
  qui porte `X-Tafarina-Proposal` applique la proposition par le chemin normal (droits, `Fill`,
  transitions, conflits), sous l'origine de la fonctionnalité au journal d'audit
  (`AuditOrigin.Use`), puis la marque acceptée ou corrigée. La suppression emporte les propositions.

**Portée par périmètre** (`Core/Perimeters/PerimeterAccess`, [PER-03 à PER-07](perimetres.md)) :
rôle effectif de l'utilisateur sur chaque périmètre, chargé une fois par requête. Le socle
filtre les registres (`InScopeAsync`), répond 404 hors portée (`VisibleAsync`, aussi pour les
routes propres d'un module), évalue `IsManager` sur le périmètre de l'enregistrement
(`ActOn`) et contrôle le choix (`ChooseAsync`) et le changement (`CheckMoveAsync`) de
périmètre. `SharedWithAll` déclare un référentiel lisible de tous (catalogue des services,
articles publiés). Les vues transverses suivent la même portée (PER-08, PER-09) : liens
(`LinkTarget.PerimeterId`, `Shared`), recherche (filtre après classement), console (pilotage
limité aux périmètres gérés) et reporting (`Core/Pilotage/ReportScope`, paramètre `perimeter`).

Règles de dépendance :
- un **module** peut utiliser le socle (auth, annuaire, `AppDbContext`) ;
- le **socle** n'importe pas le code d'un module, à l'exception de `Core/Pilotage`, `Core/Data` et `Core/Links` qui agrègent les données des modules (console, reporting, `DbSet`, registre des types reliables) ;
- un module n'appelle pas un autre module directement : les liens entre processus passent par `Core/Links` (table `ItemLinks`).

Ajouter un module : créer `Modules/<Processus>/{Controllers,Models}` — entité dérivée de `Record`, DTO implémentant `IRecordDto`, contrôleur dérivé de `RecordController` —, déclarer ses `DbSet` et l'index unique de sa référence dans `AppDbContext`, l'inscrire dans `ItemLinks.Kinds` s'il est reliable, puis son interface côté frontend (voir [frontend.md](frontend.md) § Ajouter un module).

## 4. Authentification et autorisation

```mermaid
sequenceDiagram
    participant N as Navigateur
    participant A as API
    participant AD as Active Directory
    N->>A: POST /api/auth/login (identifiant, mot de passe)
    A->>AD: bind compte de service, recherche de l'utilisateur
    A->>AD: bind avec le DN et le mot de passe de l'utilisateur
    AD-->>A: OK + groupes memberOf
    A-->>N: cookie HttpOnly tafarina_session (JWT), profil affiché
    N->>A: requêtes avec le cookie et l'en-tête X-Tafarina
```

1. `POST /api/auth/login` : l'API se connecte à l'AD avec le **compte de service** (`Ldap:BindUser`), recherche l'utilisateur (`Ldap:UserFilter`), puis valide le mot de passe par un **bind avec le DN de l'utilisateur**.
2. Les groupes `memberOf` sont comparés au mapping `Ldap:Groups` (Admin > Manager > User). Aucun groupe correspondant ⇒ connexion refusée.
3. Un **JWT** est émis avec le rôle en claim ; il porte le `sAMAccountName` renvoyé par l'annuaire, non l'identifiant tel que tapé (de même que `LoginResponse.username`). Les comparaisons d'identifiants (console « Mes … », filtre `assignee` de `GET /api/actions`) ignorent la casse. Le jeton porte aussi les **groupes AD directs** de l'utilisateur (claims `adgroup`, nom court) : « les miens » (`owner=me`, console, actions dont je suis R, A, C ou I) comprend ce qui est confié à l'un de ses groupes (SOC-10, PRB-26 ; `Core/Auth/Principals.cs`). Il est posé dans un **cookie** `tafarina_session` `HttpOnly`, `SameSite=Strict`, limité à `/api`, `Secure` en HTTPS (`X-Forwarded-Proto` derrière nginx) : le frontend ne le lit jamais ; il ne garde que le profil affiché, et retrouve la session par `GET /api/auth/me`. Une modification portée par le cookie exige l'en-tête `X-Tafarina: 1` (CSRF, 403 sinon). Un client d'API (script, [application mobile](https://github.com/tafarina-project/tafarina-mobile)) demande le jeton à la connexion (`returnToken`) et l'envoie en `Authorization: Bearer` ([ADR-0018](../decisions/adr-0018-jeton-en-cookie-httponly-et-csp.md)).
4. Côté API, trois policies imbriquées : `User` (tous les rôles), `Manager` (Manager + Admin), `Admin`.
5. La console (`GET /api/console`) compose sa réponse **côté serveur** selon le rôle du jeton ; le frontend n'y reçoit que les blocs autorisés, classés pour mettre l'actionnable en premier.

Modèle de sécurité et points de durcissement : [`securite.md`](securite.md).

## 5. Modèle de données

Une base PostgreSQL, un `AppDbContext` unique déclarant les entités de tous les modules.
Module Gestion des problèmes : `Problem 1──∞ RcaAnalysis`, `Problem 1──∞ CorrectiveAction 1──∞ RaciAssignment`,
analyses RCA stockées en JSON (`DataJson`) pour ajouter une méthode sans évolution de
schéma. Autres processus : une table par entité dérivée de `Record`, plus
`CiRelationships` (CI ↔ CI) et `Agreements → Services` ; liens inter-processus dans `ItemLinks`. Détail des tables, contraintes et formats JSON : [`base-de-donnees.md`](base-de-donnees.md).

Sérialisation JSON de l'API : `ReferenceHandler.IgnoreCycles` (`backend/Program.cs`), car
les entités EF sont renvoyées avec leurs navigations (`Analysis → Problem → Analyses`).

## 6. API (résumé)

| Méthode / Route | Policy | Rôle métier | Emplacement |
|---|---|---|---|
| GET `/api/admin/users`, GET `/api/admin/health`, GET `/api/admin/audit`, GET `/api/admin/audit/export`, GET `/api/admin/duplicates`, POST `…/duplicates/merge`, POST `…/duplicates/dismiss` | Admin | Utilisateurs et rôles (annuaire, ADM-10 à ADM-13), doublons (détection, fusion, ADM-40 à ADM-42), santé de la plateforme, journal d'audit global et export CSV (ADM-20 à ADM-31) | Core/Administration |
| POST `/internal/proposals` | Jeton du conteneur `features`, port interne | Dépôt d'une proposition, vérifiée (OPT-14) | Core/Features |
| GET, PUT `/internal/assisted-cmdb/analyses/{id}` ; GET `/internal/configuration-items?perimeter=&after=` | Jeton du conteneur `features`, port interne, CMDB assistée activée | Analyse de la CMDB assistée : lecture par le conteneur, comptes rendus (En cours, Terminée, En échec avec motif) ; CI d'un périmètre, page après page (CMA-01, OPT-13) | Modules/ServiceConfigurationManagement |
| POST `/internal/outages` | Jeton du conteneur `features`, port interne, tri activé | Signalement d'une panne probable par le tri assisté : groupe formé (gestionnaires notifiés une fois), mis à jour ou fermé ; un seul périmètre (TRI-07, TRI-11) | Modules/IncidentManagement |
| GET `/api/incidents/{id}/triage` | User, incident visible, tri activé (404 sinon) | Panne probable de l'incident pour le bandeau : nombre, depuis, lien, membres visibles, parent proposé, déclaration majeure possible (TRI-07) | Modules/IncidentManagement |
| POST `/api/triage/suggest` | User, tri activé (404 sinon) | Suggestions à la saisie d'un incident, relayées au conteneur `features` en 2 s au plus (OPT-16), dans les périmètres de l'agent ; sources et incidents proches visibles seulement (TRI-02, TRI-11) | Modules/IncidentManagement |
| GET `/internal/incidents/{id}`, `/internal/incidents/open`, POST `/internal/search/similar` ; GET `/internal/configuration-items?ids=`, `/internal/services`, `/internal/categories?practice=` | Jeton du conteneur `features`, port interne, fonctionnalité qui s'en sert activée (403 sinon : `[InternalFeature]`) | Lectures du tri assisté dans les vues de l'API publique : incident et CI reliés, voisins résolus dans les périmètres donnés, CI, services, catégories (OPT-13, [tri § 5](tri-assiste-des-tickets.md#5-api)) | Modules/IncidentManagement, Modules/ServiceConfigurationManagement, Modules/ServiceLevelManagement, Core/Itil |
| GET `/api/<pratique>/{id}/proposals`, POST `…/{id}/proposals/{proposition}/reject` ; PUT `/api/<pratique>/{id}` avec `X-Tafarina-Proposal` | User, droit de modifier | Propositions d'un enregistrement, rejet, acceptation par la route de la pratique (OPT-15) | Core/Records |
| GET `/internal/events` | Jeton du conteneur `features`, port interne 8081 seulement | Fil d'événements des fonctionnalités optionnelles, curseur, purge à 7 jours (OPT-10 à OPT-12) | Core/Features |
| GET `/api/features` | User | Clés des fonctionnalités optionnelles activées, lues par le registre de l'interface (OPT-04) | Core/Features |
| GET, POST `/api/me/tokens`, DELETE `/api/me/tokens/{id}`, GET `/api/me/tokens/current` ; GET `/api/admin/tokens`, DELETE `/api/admin/tokens/{id}` | User ; aucune pour `current` ; Admin — serveur MCP activé (404 sinon) | Jetons d'accès personnels du serveur MCP : création, liste, révocation (MCP-03, MCP-04, MCP-09) ; le jeton présenté, pour le conteneur `mcp`, 401 sans jeton personnel valide (MCP-01) | Core/Auth |
| GET `/api/admin/features`, PUT `/api/admin/features/{key}` | Admin | Fonctionnalités optionnelles : conteneur contrôlé, dépendances, activation et coupure tracées (OPT-01 à OPT-07, [ADR-0023](../decisions/adr-0023-fonctionnalites-optionnelles-et-modele-de-langage.md)) | Core/Features |
| GET, PUT `/api/admin/features/{key}/settings` ; GET `/internal/features/{key}/settings` | Admin ; jeton du conteneur, port interne, fonctionnalité activée | Réglages propres d'une fonctionnalité, bornés et tracés au journal d'audit ; lus par le conteneur (OPT-02, OPT-07, TRI-13) | Core/Features |
| GET, PUT `/api/admin/settings/language-model`, POST `…/test`, GET `…/usage` ; GET `/internal/language-model`, POST `/internal/language-model/calls` | Admin ; jeton du conteneur, port interne, CMDB assistée ou rédaction assistée activée | Modèle de langage : réglages, emplacement vérifié par résolution, clé au coffre jamais renvoyée ; essai par le conteneur, compteurs ; lecture par le conteneur, traces des appels gardées 90 jours (OPT-20, OPT-22, OPT-23, OPT-26, OPT-27) | Core/Features |
| GET/PUT `/api/admin/settings/mail`, POST `…/mail/test`, GET/PUT `/api/admin/settings/storage`, POST `…/storage/test` | Admin | Messagerie (SMTP) et stockage S3 des pièces jointes, réglés et essayés depuis la console (ADM-60 à ADM-63, [ADR-0020](../decisions/adr-0020-pieces-jointes-s3-et-smtp-configurables.md)) | Core/Platform |
| GET `/api/organisation`, GET `/api/organisation/logo?theme=&v=` ; GET `/api/organisation/calendar` ; GET/PUT `/api/admin/settings/organisation`, PUT/DELETE `/api/admin/settings/organisation/logo?theme=` | — (anonyme) ; User ; Admin | Organisation : identité publique et fuseau (lus sans session par la page de connexion et l'application mobile), logos, calendrier ouvré proposé à un nouveau service ; réglages de l'Admin, un champ absent inchangé, tracés au journal ([ORG-01 à ORG-18](organisation.md), [ADR-0029](../decisions/adr-0029-identite-et-heure-de-l-organisation.md)) | Core/Organisation |
| GET `/api/categories?practice=`, POST, PUT `/{id}`, DELETE `/{id}` | User (lecture), Manager (écriture) | Catégories d'incident et de problème (ADM-50 à ADM-52, SOC-27) | Core/Itil |
| GET `/health/live`, GET `/health/ready` | — (anonyme) | Sondes de l'orchestrateur (O1) : vie du processus ; disponibilité, base comprise (503 sinon). Réponse réduite à l'état (`Healthy`, `Unhealthy`) | Program.cs, Core/Observability |
| POST `/api/auth/login`, POST `/logout`, GET `/me` | — (`me` : User) | Authentification AD → cookie de session (jeton dans la réponse sur `returnToken`), déconnexion, utilisateur de la session | Core/Auth |
| GET `/api/console?perimeter=&limit=` | User | Console par rôle, orientée action (blocs « à traiter » / « à suivre ») ; `limit` (1 à 50) plafonne chaque liste ; sans lui, chaque liste s'arrête à 1 000 lignes ; les totaux réels sont toujours dans `totals`, comptés en base pour les listes les plus longues (#823) | Core/Pilotage |
| GET `/api/console/counters` | User | Compteurs des files de la navigation : actifs du sas à traiter, propositions ouvertes de la CMDB assistée, dans les périmètres gérés (NAV-04) | Core/Pilotage |
| GET/POST `/api/problems`, GET `/api/problems/{id}`, GET `/api/problems/transitions` | User | Liste (filtres statut, texte, `owner`, `perimeter`), détail, déclaration | Modules/ProblemManagement (socle) |
| PUT `/api/problems/{id}` | Manager du périmètre | Qualification, statuts, cause racine, contournement, gestionnaire du problème ; transition forcée (Admin) | Modules/ProblemManagement (socle) |
| DELETE `/api/problems/{id}`, GET `/{id}/deletion` | Admin | Suppression ; ce qu'elle emporte (SOC-14). Chaque registre du socle sert le même `GET …/{id}/deletion` | Modules/ProblemManagement, Core/Records |
| GET/POST/PUT `/api/problems/{id}/analyses[...]` | User | Analyses RCA (DELETE : Manager) | Modules/ProblemManagement |
| GET `/api/actions`, POST `/api/problems/{id}/actions`, PUT `/api/actions/{id}`, POST `/{id}/request-approval`, PUT `/{id}/change` | User | Actions + RACI, approbation par l'A (PRB-25), changement du correctif (PRB-27) (DELETE : Manager) | Modules/ProblemManagement |
| GET/POST/PUT `/api/incidents[/{id}]` | User | Incidents (DELETE : Admin) ; vues du registre : `major=1` (majeurs), `sla=risque` (SLA en risque ou dépassé, INC-24) | Modules/IncidentManagement |
| GET/POST/PUT `/api/requests[/{id}]` | User | Demandes ; Approuvée/Rejetée : Manager (DELETE : Admin) | Modules/ServiceRequestManagement |
| GET/POST/PUT `/api/changes[/{id}]`, GET `/api/changes/schedule?from=&to=` (`to` exclu, facultatif), GET `/api/changes/{id}/conflicts` | User | Changements, calendrier et conflits ; Autorisé/Rejeté : Manager (DELETE : Admin) | Modules/ChangeEnablement |
| GET/POST/PUT `/api/configuration-items[/{id}]`, GET `/{id}/impact`, GET `/impact-of?type=&id=`, GET `/inventory`, POST `/{id}/relations`, POST `/{id}/verify`, DELETE `/relations/{id}`, GET `/attribute-types`, POST `/import` (Admin), GET `/map`, `/{id}/map?depth=`, GET/PUT `/{id}/reconstruction`, POST `/{id}/restoration-tests`, GET `/critical`, `/restoration-due` | User | CI, attributs par type (CFG-16), import CSV (CFG-30), relations, cartes de la CMDB et d'un CI en trois tiers (CAR-06 à CAR-08), fiche de reconstruction et tests de restauration (CAR-15, CAR-17), composants critiques et tests à refaire (CAR-14, CAR-17), vue d'impact transitive, services touchés, incidents et changements ouverts reliés (MCP-05), impact d'un changement (CFG-20), rapport d'inventaire (CFG-39), vérification par le propriétaire ou un gestionnaire (CFG-15) (DELETE d'un CI : Admin) | Modules/ServiceConfigurationManagement |
| `/api/discovery/staging[/{id}]` (GET : `open=true` pour les actifs à traiter, `page` et `size` avec le total dans `X-Total-Count`, `assisted` par actif la CMDB assistée activée ; `summary`, POST `reconcile`, `ignore`, `restore`, DELETE), `/api/discovery/jobs[/{id}]` (GET, POST, PUT, POST `run`, DELETE : Admin ; POST et PUT d'une tâche avec identifiant du coffre : Admin pour le type, la cible, le port et l'identifiant, CFG-46), `/api/discovery/credentials[/{id}]` (GET ; écriture : Admin), `/api/discovery/end-of-life[/{id}]` (GET ; écriture : Manager), `/api/discovery/mac-vendors` (GET ; POST `import` : Admin), `/api/discovery/ssh-host-keys[/{id}]` (GET ; POST `accept`, DELETE : Admin), `/api/discovery/relations[/{id}]` (GET, POST `accept`, `dismiss`), `/api/discovery/agent-tokens[/{id}]` (GET, POST, DELETE), `/api/discovery/agents[/{id}]` (GET, DELETE ; PUT `settings`) | User, gestionnaire du périmètre | Sas de staging, tâches de scan, coffre d'identifiants, fins de support, constructeurs par préfixe MAC, clés d'hôte et certificats, relations proposées (CFG-40 à CFG-55), jetons d'enrôlement, agents d'inventaire et leur fréquence (CFG-58 à CFG-62) ; exécution en tâche de fond (`DiscoveryWorker`, file `DiscoveryQueue`) | Modules/ServiceConfigurationManagement |
| POST `/api/agent/enroll` ; POST `/api/agent/report` | Sans session : jeton d'enrôlement, puis `Authorization: Agent <id>.<secret>` | Enrôlement et rapports des agents d'inventaire, au sas par `MatchingEngine` (CFG-59 à CFG-61) ; réseau de l'organisation seulement (ADR-0026) | Modules/ServiceConfigurationManagement |
| GET/POST `/api/changes/{id}/approvals` ; `/api/change-freezes` (GET `?from=&to=`) ; `/api/standard-changes` | User ; écriture Manager | CAB (CHG-20), périodes de gel (CHG-25), modèles standard (CHG-26), revue d'un modèle suspendu (`/api/standard-changes/{id}/review`, CHG-27) | Modules/ChangeEnablement |
| GET `/api/request-catalog[/{id}]` ; POST/PUT (Manager) ; DELETE (Admin) | User | Catalogue de demandes (REQ-20) | Modules/ServiceRequestManagement |
| GET `/api/services`, `/api/services/{id}/map`, `/api/services/{id}/degradation`, `/api/services/{id}/reconstruction[?format=csv]`, `/api/services/continuity`, `/api/agreements`, `/api/agreements/{id}/compliance` ; POST/PUT ; POST `/api/agreements/{id}/reviews` | User ; écriture Manager | Catalogue des services (RTO et RPO cibles, CAR-04 ; carte d'un service et écarts de continuité, CAR-05, CAR-13 ; dégradation de proche en proche, CAR-09 ; ordre et durée de reconstruction, CAR-16, CAR-18 ; continuité des services), SLA, respect mesuré (SLM-20), disponibilité mesurée (SLM-21) et revues (SLM-22) (DELETE : Admin) | Modules/ServiceLevelManagement |
| GET/POST/PUT `/api/knowledge[/{id}]` | User | Articles ; Publié, Archivé, réactivation : Manager (DELETE : Admin) | Modules/KnowledgeManagement |
| POST `/api/knowledge/{id}/submit`, `/review`, `/archive-request` ; GET `/{id}/usage` | User ; revue et archivage : responsable ou Manager | Soumission, revue, demande d'archivage, utilisation (KB-14, KB-17, KB-21) | Modules/KnowledgeManagement |
| GET/POST `/api/knowledge/{id}/feedback`, GET `/{id}/versions` | User | Retour des lecteurs (KB-13), versions publiées (KB-15) | Modules/KnowledgeManagement |
| GET/POST/PUT `/api/improvements[/{id}]`, POST `/{id}/follow-up` | User | Améliorations, contrôle de durabilité (CSI-15) ; Validée/Abandonnée : Manager (DELETE : Admin) | Modules/ContinualImprovement |
| GET `/api/assessments[/{id}]`, `/{id}/questionnaire`, `/{id}/score`, `/{id}/export`, `/{id}/compare/{otherId}` ; PUT `/{id}/responses/{requirementId}` ; POST `/{id}/responses/{requirementId}/evidence`, DELETE `/{id}/evidence/{evidenceId}` | User | Évaluations NIS 2 : consultation, réponses et preuves (NIS-08), scores et plan de traitement (NIS-14), comparaison (NIS-09), export (NIS-17) | Modules/ComplianceAssessment |
| POST/PUT `/api/assessments[/{id}]`, POST `/{id}/improvements` | Manager | Création, validation, réouverture ; action d'amélioration depuis un écart (DELETE : Admin) | Modules/ComplianceAssessment |
| GET `/api/compliance/referential` ; POST `/api/compliance/referential/import`, POST `…/structure`, GET `…/structure/export`, POST `…/structure/embedded`, PUT `…/requirements/{id}/level` : Admin | User | Référentiel NIS 2 en vigueur, import du texte, import (CSV ou XLSX) et export de la structure, retour à la structure embarquée, niveaux (NIS-26, NIS-27) | Modules/ComplianceAssessment |
| GET `/api/regulatory-notifications[/{id}]` (filtres `incident`, `regime`) ; PUT `/{id}` (contenu : User ; envois et transitions : Manager) ; POST : Manager ; DELETE : Admin | User | Déclarations réglementaires des incidents de sécurité, rubriques par régime (DRG-01 à DRG-13) | Modules/RegulatoryNotifications |
| GET `/api/services/{id}/degradation` | User | Service dégradé : CI hors service qui le supportent (CFG-18) | Modules/ServiceLevelManagement |
| GET/POST `/api/requests/{id}/tasks`, PUT/DELETE `/api/requests/{id}/tasks/{taskId}` | User (suppression : Manager) | Tâches d'exécution d'une demande (REQ-24, REQ-25) | Modules/ServiceRequestManagement |
| POST `/api/requests/{id}/satisfaction` | Demandeur, bénéficiaire | Enquête de satisfaction d'une demande close (REQ-32) | Modules/ServiceRequestManagement |
| POST `/api/requests/{id}/requalify` | Demandeur, Manager | Requalification d'une demande en changement ou en incident (REQ-12) | Modules/ServiceRequestManagement |
| GET `/api/incidents/{id}/family`, PUT `/api/incidents/{id}/parent` | User | Incidents d'une même panne : parent et enfants, rattachement (INC-16) | Modules/IncidentManagement |
| POST `/api/incidents/{id}/qualification` | Manager | Qualification réglementaire d'un incident cyber, création des déclarations (INC-41, INC-42) | Modules/IncidentManagement |
| GET/POST/PUT `/api/projects[/{id}]`, GET `/{id}/summary` | User ; modification : chef de projet ou Manager ; Cadrage → En cours : Manager | Projets, synthèse (avancement, tolérances, risques) (DELETE : Admin) | Modules/ProjectManagement |
| GET/POST/PUT/DELETE `/api/projects/{id}/{phases,milestones,deliverables,sprints,workitems,risks,issues}[/{id}]`, POST `phases/{id}/approve`, GET `sprints/{id}/burndown` | User ; phases, jalons, sprints, suppressions, validations : chef de projet ou Manager | Composants du projet ; 400 si le composant n'est pas actif | Modules/ProjectManagement |
| GET `/api/perimeters` | User | Périmètres en service (sélecteurs) | Core/Perimeters |
| GET/POST/PUT `/api/admin/perimeters[/{id}]`, DELETE `/{id}` (douce), POST `/{id}/restore`, DELETE `/{id}/purge` ; GET/POST `/{id}/assignments`, DELETE `/api/admin/assignments/{id}` | Admin | Périmètres et affectations, compteurs par pratique ([PER-01, PER-02, PER-12](perimetres.md)) | Core/Perimeters |
| GET `/api/notifications`, POST `/api/notifications/{id}/read`, POST `/api/notifications/read-all` | User | Mes notifications (compte, groupes, périmètres gérés ; SOC-21, SOC-23) | Core/Notifications |
| GET/PUT `/api/me/mail-preferences` (`mode`, `address`) | User | Mes courriels de notification : aucun, immédiat, résumé quotidien (SOC-22) | Core/Notifications |
| POST `/api/notifications/run` | Admin | Relevé immédiat des notifications datées, puis envoi des courriels (`MailDispatch`, SOC-22) (sinon toutes les 15 minutes, `DatedEventsWorker`) | Core/Notifications |
| GET `/api/attachments?type=&id=`, POST `/api/attachments` (multipart : `type`, `id`, `file`), GET `/api/attachments/{id}/content`, DELETE `/api/attachments/{id}` | User | Pièces jointes dans le stockage compatible S3 ([SOC-25](regles-metier.md#8-notifications), ADR-0020) ; retrait : auteur, gestionnaire du périmètre ou Admin | Core/Attachments |
| GET `/api/comments?type=&id=`, POST `/api/comments`, DELETE `/api/comments/{id}` | User | Commentaires publics et notes de travail ([SOC-24](regles-metier.md#9-traçabilité-commentaires-administration)) ; retrait : auteur ou Admin | Core/Comments |
| GET `/api/links?type=&id=`, POST `/api/links`, DELETE `/api/links/{id}` | User | Liens inter-processus, lus dans les deux sens | Core/Links |
| GET `/api/links/resolve?reference=` | User | Fiche désignée par sa référence, pour la palette « Aller à » ; 404 hors de ses périmètres (NAV-03, PER-08) | Core/Links |
| GET `/api/audit?type=&id=` | User | Historique d'un enregistrement (journal d'audit, SOC-20) ; visibilité de la fiche (PER-05), 404 hors périmètre ; périmètres et paramètres : Admin | Core/Audit |
| PUT `…/{id}?force=true&reason=` | Admin | Transition forcée hors graphe, motif obligatoire et tracé (SOC-05) | Core/Audit, socle des pratiques et module Problèmes |
| GET `/api/directory/search?q=` | User | Recherche utilisateurs/groupes AD (sélecteur RACI) | Core/Directory |
| GET `/api/reports/dashboard/{overview,incidents,requests,problems,changes-projects,compliance,configuration,assisted}?from=&to=&service=` | User (`assisted` : gestionnaire d'un périmètre, 403 sinon) | Tableau de bord par onglet ([reporting](reporting.md), REP-01 à REP-70) | Core/Pilotage |
| GET `/api/reports/summary` | User | Indicateurs : problèmes (statuts, priorités, catégories, retards, MTTR, volumétrie), MTTR incidents, taux de changements réussis, incidents majeurs ouverts, volumétrie par processus | Core/Pilotage |
| GET `/api/search?q=&types=&limit=`, `/api/search/similar?type=&id=` | User | Recherche hybride, cas similaires ([recherche](recherche.md)) | Core/Search |
| GET `/api/search/status`, POST `/api/search/reindex` | Admin | État et reconstruction de l'index de recherche | Core/Search |

## 7. Frontend

```
src/
├── api.js                        # client fetch, cookie de session HttpOnly (ADR-0018) ; 401 ⇒ retour /login
├── App.jsx                       # déclaration des routes
├── styles.css                    # jetons de design, thèmes clair/sombre
├── core/                         # socle UI, transverse aux processus
│   ├── navigation.js, navMemory.js # espaces, palette, épinglés et récents (NAV-01 à NAV-06)
│   ├── components/               # Layout (rail d'espaces et panneau), CommandPalette, fiche commune
│   │                             # (RecordList, RecordDetail, RecordActions, RecordBlocks, RecordForm),
│   │                             # Notice, ConfirmDialog, Comments, LinkedItems, RaciEditor…
│   └── pages/                    # Login, Console, Reporting, Preferences, admin/, settings/
└── modules/
    ├── registry.js               # espaces, modules, sections : source unique de la navigation (ADR-0027)
    └── <pratique>/               # config.jsx (champs, colonnes, transitions) et pages propres ;
                                  # problem-management : analyses FiveWhys, Ishikawa, FtaTree
```

Détails (registre des modules, thème, design) : [frontend.md](frontend.md).

## 8. Build et déploiement

- `docker compose up -d --build` : build multi-étapes (SDK .NET → runtime ASP.NET ; node → nginx), projet compose `s-aloha`.
  Les images de base sont désignées par leur nom qualifié (`docker.io/library/…`), accepté par Docker et exigé par buildah.
- Frontend exposé sur **:80**, API sur **:8080** (Swagger : `/swagger`).
- Configuration, Active Directory, mise à jour d'une installation existante : [`exploitation.md`](exploitation.md).
- Points de durcissement avant production : [`securite.md`](securite.md#points-de-durcissement-avant-production).

## 9. Tests

| Suite | Commande | Outillage |
|---|---|---|
| API (intégration) | `TESTCONTAINERS_RYUK_DISABLED=true dotnet test tests/SAloha.Api.Tests` | xUnit + `WebApplicationFactory` sur un PostgreSQL jetable (Testcontainers 4.17, image `pgvector/pgvector:0.8.7-pg18`) ; **Docker requis** |
| Conteneur `features` | `dotnet test tests/SAloha.Features.Tests` | xUnit + `WebApplicationFactory` sur l'hôte (jeton du conteneur, contrôle de santé), règles du tri assisté en fonctions pures, et tri de bout en bout contre un port interne factice de l'API (fil d'événements, lectures, propositions) ; connecteur du modèle de langage contre un serveur d'inférence factice (pseudonymisation, schéma, essais, délai, une requête à la fois) ; analyse de la CMDB assistée de bout en bout contre une API et un modèle factices, sans base ; serveur MCP (dossier `Mcp/`) par le client du SDK contre une API publique factice (transport, origine, jeton, outils, marquage, limites, journal) |
| Agent d'inventaire | `dotnet test tests/SAloha.Agent.Tests` | xUnit, sans réseau ni base : calendrier, configuration, identité, cycle contre une API simulée, certificat, lecture de l'inventaire ; son cycle contre la vraie API est dans les tests de l'API (`AgentEndToEndTests`) — [détail](agent-d-inventaire.md#8-construction-et-tests) |
| Frontend | `cd frontend && npm test` | Vitest + Testing Library (jsdom) |

- L'API, le conteneur `features`, l'agent d'inventaire et leurs projets de tests ciblent **net11.0** ; un seul SDK suffit, en local comme
  en CI.
- Les jetons sont signés par la fixture (`ApiFixture`) avec la clé de configuration :
  l'Active Directory n'est pas sollicité.
- Les tests d'API sont répartis en **collections par domaine**, chacune avec sa base et son API
  (sa propre `ApiFixture`), que xUnit mène en même temps : `api` (socle, administration, droits,
  recherche ; par défaut), `api-cmdb`, `api-fonctionnalites`, `api-pratiques` ; les classes
  d'une même collection passent l'une après l'autre. Deux classes qui touchent un même état
  statique de l'API restent ensemble ; `api-seul` passe seule, après les autres (annuaire ou service
  d'embeddings factices coupés par un indicateur statique) ; un cache d'aide aux tests se garde
  par fixture. Une nouvelle classe va dans la collection de
  son domaine.
- Couverture actuelle : bloquants B1 à B3 et majeurs M1, M2, M4, M5, M6 de la
  [revue fonctionnelle](../archives/revue-fonctionnelle-2026-10-06.md) — 6 tests d'API
  (`ProblemReferenceTests`, `ProblemLifecycleTests`) et 4 tests d'interface
  (`ProblemDetail.test.jsx`, `FtaTree.test.jsx`), qui échouent tous sur le code d'avant correctif ;
  modules ITIL — 23 tests d'API (`ItilModulesTests` : référence et statut inconnu par module,
  créations simultanées, décisions de gestionnaire, conditions de statut, liens, console,
  constats de la revue de code : changement rejeté, type d'un changement autorisé, amélioration
  abandonnée, conditions tenues hors changement de statut, longueurs, registre allégé ;
  F9 et F10 : article retouché, changement modifié) ; mise à niveau du schéma — 2 tests
  (`MigrationTests` : base créée par `EnsureCreated` avant et après les modules ITIL) ; et 2 tests
  d'interface (`RecordForm.test.jsx` : conversions formulaire ↔ API).
- **Taux de couverture de l'API** (Q5) : mesuré à chaque fusion sur `main` (et non sur les pull
  requests depuis le 2026-12-15 : il y rejouait les mêmes tests sans rien bloquer) par le job
  **Couverture**, qui rejoue les tests du job **API** instrumentés par coverlet
  (`--collect:"XPlat Code Coverage"`), en parallèle, sans seuil bloquant : l'instrumentation
  ajoutait au job API environ 50 s avant le premier test (2026-12-11). Les taux de lignes et de
  branches se lisent dans le résumé du job ; le rapport détaillé (HTML, par classe) est publié
  en artefact `couverture-api`, gardé 14 jours. Les migrations, générées, en sont exclues. En
  local : la même commande `dotnet test` avec `--collect:"XPlat Code Coverage"`, puis
  ReportGenerator sur `coverage.cobertura.xml`.
- **Formatage du code C#** (Q5, depuis le 2026-12-11) : le job **API** commence par
  `dotnet format whitespace --folder --verify-no-changes`, sur tout le dépôt, selon
  [`.editorconfig`](../../.editorconfig) : indentation de 4 espaces et style compact du code
  (plusieurs membres d'un initialiseur ou d'un type anonyme par ligne, instructions et blocs courts
  sur une ligne, contenu d'un `case { … }` au niveau du `case`). Seuls les blancs sont contrôlés,
  ni le nommage ni les analyseurs. En local, `dotnet format whitespace --folder` corrige.

### Intégration continue

Chaque pull request rejoue ces contrôles : tests de l'API et de l'interface, documentation,
construction des images, analyse de sécurité du code et des dépendances.

<!-- site:hors -->
[`.github/workflows/ci.yml`](../../.github/workflows/ci.yml) rejoue ces contrôles à chaque
push sur `main` et sur chaque pull request, en douze jobs : **API** (formatage du code C#, tests ci-dessus, agent d'inventaire compris, et
`dotnet list package --vulnerable`), **Couverture** (les mêmes tests instrumentés, sur `main`
seulement, taux publiés sans seuil), **Interface** (`npm ci`, tests, build,
`npm audit` haut et critique par `scripts/check-audit-npm.py` : exception datée possible
pour l'outillage de build et de test, jamais pour le paquet livré), **Documentation** (`scripts/check-docs.py`) et
**Images Docker** (construction de front de toutes les images, par `scripts/publier-images.sh --sans-envoi`), **DCO** (chaque commit porte le
`Signed-off-by` de son auteur, bots exceptés ;
[ADR-0010](../decisions/adr-0010-certificat-d-origine-dco.md) ; sur `main`, les commits
arrivés par la fusion, pour repérer un squash dont le message a perdu la signature) et, sur
une pull request seulement, **Hygiène**
(`scripts/check-hygiene.py` : trailers autres que `Signed-off-by`, sauf dans une PR venue
d'un fork, qui garde les siens (décision du 2026-12-07), et termes réservés, lus dans
le secret `HYGIENE_TERMES` ; bloquant et exigé pour fusionner depuis le 2026-11-03) ; **Recette** : la pile de démonstration construite depuis les sources sur une base
vierge (annuaire Samba AD, API, interface, conteneur `features` du profil `fonctionnalites`,
conteneur `mcp` du profil `mcp`, sans le service d'embeddings), les données
d'exemple chargées par l'API (`demo/donnees/charger.py`), puis
[`scripts/recette.py`](../../scripts/recette.py) par l'interface : connexion des trois rôles,
refus d'un vrai annuaire (mot de passe faux ou vide, compte inconnu, joker, compte sans groupe de rôle),
lecture de ses comptes et de ses groupes, scan de ses comptes d'ordinateur par une tâche de découverte
(le contrôleur de domaine arrive au sas ; une base absente fait échouer la tâche, qui le dit), jeu de données complet, santé de la base, de l'annuaire et du conteneur `features` (joignable,
jeton reconnu), serveur MCP par nginx (`/mcp` en 404 coupé ; activé, les huit outils listés et
`search` appelé avec un jeton personnel ; de nouveau 404 une fois coupé) ; c'est la recette avant fusion ;
sur une pull request seulement, **Preuve** ([`scripts/preuve.py`](../../scripts/preuve.py) :
les tests ajoutés ou modifiés par la PR, rejoués sur le code de la base, doivent échouer — sinon
ils ne prouvent pas le changement ; un code modifié sans test modifié échoue aussi ; exception
par l'étiquette `preuve-non-requise` du mainteneur, lue au moment du job : la poser puis relancer
Preuve suffit) et **Dépendances ajoutées**
(`actions/dependency-review-action` : vulnérabilité haute ou critique, licence incompatible
avec l'AGPLv3) ; **Workflows** : actionlint et zizmor (injection par expression, déclencheurs
dangereux, permissions) sur `.github/workflows/`, outils épinglés par version et empreinte ;
sur un push sur `main` seulement, une fois les quatre premiers et la Recette verts,
**Images edge** publie l'état de `main` sur ghcr.io sous le tag `edge`
([exploitation § Versions et images](exploitation.md#versions-et-images)), une publication à
la fois et seulement si le commit est encore la tête de `main`. Sur une pull request, une
nouvelle poussée annule l'exécution en cours ; sur `main`, chaque commit garde la sienne
jusqu'au bout, si bien que des fusions rapprochées sont toutes contrôlées. Actions épinglées
par SHA, jeton en lecture seule (écriture des paquets pour le seul job Images edge).
[`agent.yml`](../../.github/workflows/agent.yml) construit les archives de l'agent d'inventaire
(`scripts/publier-agent.sh`) sur une pull request qui touche l'agent, sans rien publier ; à la
publication d'une release par le mainteneur, il les atteste (`actions/attest-build-provenance`)
et les joint à la release avec `SHA256SUMS` (CFG-64), seul job à écrire dans les releases. CodeQL ([`codeql.yml`](../../.github/workflows/codeql.yml) : workflows, C# compilé et JavaScript, sur
chaque pull request, fork compris, chaque poussée de `main` et chaque semaine) et Dependabot
([`.github/dependabot.yml`](../../.github/dependabot.yml)) complètent ; les mises à jour
Dependabot mineures ou correctives se fusionnent d'elles-mêmes une fois la CI au vert
([`.github/workflows/dependabot.yml`](../../.github/workflows/dependabot.yml) : PR et commits de
Dependabot seul, type de chaque dépendance lu dans ses commits, `semver-patch` ou `semver-minor`). Cette fusion se fait
sous le jeton du workflow, qui ne déclenche ni la CI de `main`, ni Images edge, ni le Filet, et
ne supprime pas la branche : [`dependabot-suivi.yml`](../../.github/workflows/dependabot-suivi.yml),
toutes les 6 h, supprime la branche d'une PR fusionnée dont la tête n'a pas bougé et lance la
CI de `main` (`workflow_dispatch`) quand sa tête n'en a aucune ; Images edge, Filet et DCO
traitent cette exécution comme une poussée. [`garde-fous.yml`](../../.github/workflows/garde-fous.yml)
([`scripts/garde-fous.py`](../../scripts/garde-fous.py)), rejoué quand une étiquette change,
refuse une PR qui supprime, réduit ou désactive des tests (`Skip`, `.skip`, `.only`, moins
d'assertions) ou qui modifie l'outillage de vérification (workflows, scripts de contrôle,
configuration des tests) sans l'étiquette `outillage` du mainteneur ; il pose aussi la classe
de risque de la PR d'après ses chemins : `risque-doc`, `risque-code` ou `risque-sensible`
(authentification, données et migrations, périmètres, coffre, pièces jointes, exposition,
dépendances, chaîne de construction, et depuis le 2026-12-05 l'outillage de vérification
lui-même). Le script qui juge est celui de la **base** de la PR (`git show "$BASE:scripts/garde-fous.py"`),
jamais celui de sa tête : une PR qui modifie `garde-fous.py` est jugée par la version déjà
fusionnée. [`filet.yml`](../../.github/workflows/filet.yml) ouvre
une issue `main-rouge` quand la CI de `main` échoue, avec le commit, sa PR et la commande
d'annulation. Deux workflows
d'entretien : [`commentaires.yml`](../../.github/workflows/commentaires.yml)
retire des textes du compte du mainteneur (issues, commentaires, descriptions et revues de PR) un
pied de page ajouté automatiquement par un outil, dont le motif est lu dans le secret
`PIED_A_RETIRER` (les textes d'un autre auteur, même modifiés par le mainteneur, restent tels
quels) ; il agit à la publication ou à la modification, et relit chaque matin les textes des
trois derniers jours pour rattraper ceux qui lui auraient échappé ; [`fusion-office.yml`](../../.github/workflows/fusion-office.yml) repose
l'étiquette `fusion-office` sur une PR fusionnée qui ne la porte pas, quand le compte du
mainteneur y commente « Fusion d'office ». Quatre de ces contrôles existent aussi, en anglais,
dans l'[application mobile](https://github.com/tafarina-project/tafarina-mobile) : Hygiène, DCO,
Workflows et le retrait du pied de page. Chaque copie porte un repère `CTL-<n> (<nom>), version <v>` ;
une modification se reporte dans l'autre dépôt, et la version augmente des deux côtés. Une PR venue d'un fork a un jeton en lecture
seule : [`contributions.yml`](../../.github/workflows/contributions.yml) lui pose depuis la
branche par défaut `contribution-externe`, sa classe de risque et `a-verifier` (reposée à
chaque poussée), sans exécuter son code, et remercie l'auteur à la fusion. GitHub bloque par
défaut le déclencheur `pull_request_target` sur un dépôt public : une politique Actions du
dépôt (Settings › Actions › Policies) l'autorise pour ce seul workflow ; sans elle, chaque
exécution échoue au démarrage (constaté du 2026-12-05 au 2026-12-07). Une telle PR se
fusionne par rebase : ses commits arrivent tels quels, avec leur auteur et leur
`Signed-off-by`, que le job DCO de `main` contrôle. Voir
[sécurité § Contrôles du dépôt](securite.md#contrôles-du-dépôt).

<!-- /site:hors -->
