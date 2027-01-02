# 🗄️ Base de données

> PostgreSQL 16 via Entity Framework Core 11 (Npgsql). Base et utilisateur `tafarina` par défaut, contexte unique `backend/Core/Data/AppDbContext.cs`.

<sub>[← Documentation](../readme.md) · [Produit](produit.md) · [Règles métier](regles-metier.md) · [Architecture](architecture.md) · [Base de données](base-de-donnees.md) · [Frontend](frontend.md) · [Exploitation](exploitation.md) · [Sécurité](securite.md) · [Glossaire](glossaire.md)</sub>

## Gestion du schéma

Le schéma est tenu par les **migrations EF** (`backend/Core/Data/Migrations`), appliquées
au démarrage de l'API par `DatabaseSchema.Migrate` (`backend/Core/Data/DatabaseSchema.cs`) ;
l'historique est dans la table `__EFMigrationsHistory`
([ADR-0008](../decisions/adr-0008-migrations-ef.md)).

| Migration | Contenu |
|---|---|
| `Initial` | Schéma du module Problèmes : `Problems`, `Analyses`, `Actions`, `RaciAssignments` — identique à ce que créait `EnsureCreated` avant les modules ITIL |
| `Lot1Validations` | Colonnes des validations du lot 1 : `Incidents.ResolutionCode`, `Incidents.FirstResponseAt`, `ServiceRequests.RejectionReason`, `Changes.RejectionReason`, `Improvements.AbandonReason`, `Problems.ClosureCode`, `Problems.ResolvedAt` |
| `IncidentSlaMetrics` | Colonnes des indicateurs d'incident : `Incidents.ResolutionDueAt` (INC-21), `Incidents.OccurredAt` (INC-27), `Incidents.FirstContactResolution`, `Incidents.OwnerChanged` (INC-23) |
| `KnowledgeLifecycle` | Colonnes du cycle des articles : `KnowledgeArticles.SubmittedAt`, `SubmittedBy` (KB-21), `LastReviewedAt`, `LastReviewedBy`, `ArchiveRequestedAt`, `ArchiveRequestedBy`, `ArchiveRequestReason` (KB-17) |
| `ProjectManagement` | Le projet et ses composants : `Projects`, `ProjectPhases`, `Milestones`, `Deliverables`, `Sprints`, `WorkItems`, `ProjectRisks`, `ProjectIssues` ([gestion de projet](processus/gestion-de-projet.md)) |
| `Lot1RightsAndStatuses` | Colonnes de l'étape 4 du lot 1 (droits et statuts) : `Incidents.ReopenCount`, `Incidents.ReopenReason` (INC-11), `ServiceRequests.CancelledAt` (REQ-09) |
| `DuplicateDismissals` | Table `DuplicateDismissals` : paires écartées (« pas un doublon », ADM-42) — type, identifiants dans l'ordre croissant (unique), auteur, date |
| `Attachments` | Table `Attachments` (enregistrement visé, nom, type, taille, empreinte SHA-256, clé dans le stockage, auteur, date), index (type, id) (SOC-25) |
| `MailNotifications` | Table `MailPreferences` (choix de courriel d'un compte, adresse, rôle et groupes relevés, envoyé jusqu'à) ; colonne `MailSettings.PublicUrl` (SOC-22) |
| `Lot3Fin` | Colonnes `Improvements.FollowUpDate`, `FollowUpDoneAt`, `FollowUpDoneBy`, `FollowUpHolds`, `FollowUpNote` (CSI-15) ; `RegulatoryNotifications.Severity`, `CompromiseIndicators`, `BreachNature`, `LikelyConsequences` (DRG-08) |
| `ConfigurationLot3` | Colonne `ConfigurationItems.Attributes` (jsonb, `{}` pour les CI existants, CFG-16) |
| `KnowledgeLot3` | Tables `KnowledgeArticleVersions` (versions publiées, KB-15) et `KnowledgeFeedbacks` (un vote par lecteur, KB-13), en cascade ; colonnes `KnowledgeArticles.Version`, `HelpfulCount`, `NotHelpfulCount` |
| `ProblemChangeLot3` | Colonnes `StandardChangeModels.SuspendedAt`, `SuspendedByChangeId`, `SuspendedByChange`, `ReviewedAt`, `ReviewedBy`, `ReviewNote` (CHG-27) |
| `IncidentParent` | Colonne `Incidents.ParentId` (INC-16), clé étrangère vers l'incident parent, mise à null à sa suppression |
| `PlatformSettings` | Tables `MailSettings` (SMTP) et `StorageSettings` (stockage S3 des pièces jointes), une ligne chacune, secrets chiffrés par le coffre (ADM-60, ADM-61) |
| `RequestTasksSatisfaction` | Tables `RequestCatalogTasks` (tâches prédéfinies d'un modèle) et `RequestTasks` (tâches d'une demande), en cascade (REQ-24) ; colonnes `ServiceRequests.SatisfactionScore`, `SatisfactionComment`, `SatisfactionAt` (REQ-32), `AutoClosed` (REQ-11) |
| `IncidentProblemLot2` | Colonnes `Incidents.Channel`, `CallerId`, `CallerDisplayName` (INC-04, INC-05), `EscalationReason` (INC-17) ; `Problems.Source` (PRB-20, « Proactif » pour les problèmes existants) ; `Analyses.ValidatedAt`, `ValidatedBy` (PRB-07) |
| `RequestContestRequalify` | Colonnes `ServiceRequests.ContestReason` (REQ-10) et `ServiceRequests.CancelReason` (REQ-12) |
| `ChangeFollowUps` | Colonnes `Changes.ConflictComment` (CHG-22) et `Changes.ImplementedAt` (CHG-31) |
| `RegulatoryNotifications` | Colonnes de l'incident de sécurité : `Incidents.IsSecurity`, `QualifiedAt`, `QualifiedBy`, `Nis2Important`, `Nis2Reason`, `PersonalDataBreach`, `PersonalDataBreachReason` (INC-40, INC-41) ; table `RegulatoryNotifications` (`DRG-AAAA-NNNN`) : incident (clé étrangère, suppression en cascade), régime, autorité, prise de connaissance, échéances et envois, contenu, versions envoyées ; unique par incident et régime (DRG-03) |
| `RestorationTestExerciseStep` | Colonne `RestorationTests.ExerciseStepId`, nullable et indexée : l'étape d'exercice qui a enregistré le test (SCM-06), pour le remplacer si son issue est corrigée après la fin (SCM-18, #928) ; vide pour un test saisi sur le CI et pour les tests déjà enregistrés, sans remplissage |
| `RegisterIndexes` | Index `CreatedAt` et `(PerimeterId, CreatedAt)` sur les treize tables des registres (incidents, demandes, changements, problèmes, CI, services, accords, articles, améliorations, projets, évaluations, déclarations, exercices) : chaque registre se lit du plus récent au plus ancien, dans les périmètres de l'utilisateur (#957). Aucune donnée touchée |
| `AgentEnrollmentApproval` | Colonnes `DiscoveryAgents.PendingSince` (enrôlé sous un nom déjà connu du périmètre, en attente de l'accord d'un gestionnaire ; nulle pour les agents existants, qui restent actifs), `ApprovedAt` et `ApprovedBy` (accord, date et auteur) (CFG-59) |
| `ImprovementRequirementCode` | Colonne `Improvements.RequirementCode` (code de l'exigence NIS 2 dont l'action traite l'écart, NIS-14, NIS-15), remplie pour les actions existantes reliées à une évaluation et titrées « NIS 2 <code> — » d'une exigence connue |
| `HostKeyDnsNames` | `SshHostKeys.Host` porté de 45 à 255 caractères : le nom DNS d'une API d'hyperviseur s'y retient en entier (CFG-54) |
| `Hypervisors` | Colonne `SshHostKeys.Protocol` (ssh pour les clés existantes, tls pour les certificats d'hyperviseurs) ; table `RelationProposals` (relation proposée entre deux actifs du sas, unique par source, cible et type, suppression en cascade) (CFG-54, CFG-55) |
| `SshInventory` | Colonnes `DiscoveredAssets.Services`, `ListeningPorts` ; tables `DiscoveredSoftware` (logiciels d'un actif du sas, suppression en cascade) et `SshHostKeys` (clé d'hôte par périmètre, adresse et port, unique ; empreinte en attente) (CFG-52, CFG-53) |
| `SnmpV3Interfaces` | Colonnes `DiscoveryCredentials.AuthProtocol`, `PrivProtocol` (SNMP v3) et `DiscoveredAssets.Interfaces` (table des interfaces lue par SNMP) (CFG-51) |
| `PassiveFingerprint` | Colonne `DiscoveredAssets.Banners` (bannières SSH et HTTP, CFG-49) ; table `MacVendors` : préfixe OUI (clé), constructeur, date d'import — vide tant que l'Admin n'a pas importé le registre de l'IEEE (CFG-50) |
| `Categories` | Table `Categories` : catégories d'incident et de problème (ADM-50) — pratique, nom (unique par pratique), active, auteur, date ; reprise des catégories déjà saisies (ADM-52) |
| `LastLogins` | Table `LastLogins` : compte (clé, minuscules) et date de dernière connexion, rien d'autre ; purge quotidienne après 13 mois sans connexion (ADM-12) |
| `CmdbDiscovery` | `ConfigurationItems` : identification technique (`IpAddress`, `MacAddress`, `OperatingSystem`), portefeuille applicatif (`AppCode`, `BusinessUnit`, `BusinessOwner…`, `TechnicalOwner…`, `Criticality`, `RtoHours`, `RpoHours`, `GdprSensitive`, `Nis2Scope`, `AppLifecycle`), actifs matériels (`Vendor`, `Model`, `SerialNumber`, `PurchaseDate`, `WarrantyExpiry`, `EndOfSupport`), nulles (booléens faux) pour l'existant ; index sur `SerialNumber`, `MacAddress`, `AppCode`. Tables `DiscoveredAssets`, `DiscoveryJobs`, `DiscoveryCredentials` (avec `PerimeterId`) et `EndOfLifeRules` (CFG-39 à CFG-48) |
| `Notifications` | Tables `Notifications` (destinataire : `RecipientType` User, Group ou Managers et `RecipientId` ; `PerimeterId`, cible, référence, titre, événement, auteur, date ; index sur destinataire et date) et `NotificationReads` (clé : notification et compte) — SOC-21 |
| `ChangeCabFreezeModels` | Tables `ChangeApprovals` (CHG-20 : changement — FK cascade —, approbateur, décision, commentaire, date ; unique par changement et approbateur), `ChangeFreezes` (CHG-25 : début, fin, motif, auteur), `StandardChangeModels` (CHG-26 : nom, description, plans, risque, actif, auteur, dates) ; `Changes.StandardModelId` (FK, suppression du modèle refusée tant qu'un changement en vient) |
| `ChangeActualDatesReview` | `Changes.ActualStart`, `ActualEnd` (CHG-14), `PirNotes` (CHG-15), nulles pour l'existant |
| `RequestCatalog` | Table `RequestCatalogItems` (nom, description, service — mise à null à sa suppression —, approbation requise, délai cible, groupe d'exécution, actif, auteur, dates) ; `ServiceRequests.CatalogItemId` (FK, suppression du modèle refusée tant qu'une demande en vient) — REQ-20 à REQ-23 |
| `AgreementComplianceTarget` | `Agreements.ComplianceTarget` (numeric(5,2), nul pour l'existant : pas d'alerte) — SLM-20, SLM-23 |
| `ServiceHoursOnHold` | `Services.WorkingDays`, `OpeningTime`, `ClosingTime`, `Holidays`, `TimeZone` (SLM-14) ; `Incidents.OnHoldReason` (INC-07), `OnHoldSince`, `HeldMinutes` (INC-22, 0 pour l'existant) |
| `ServiceCatalogLinks` | `ServiceId` (FK → `Services`, mise à null à la suppression du service, index) sur `Incidents`, `Problems`, `ServiceRequests` ; `ServiceRequests.AffectedService` ; reprise : un `AffectedService` égal (casse ignorée) au nom d'un service rattache l'incident ou le problème à ce service (SLM-10, INC-20) |
| `AgreementReviewResponse` | `Agreements.ResponseHoursP1` à `P4` (SLM-13), `Incidents.ResponseDueAt` ; table `AgreementReviews` (SLM-22 : SLA, date, auteur, constats, décisions, prochaine revue ; FK cascade) |
| `AssessmentEvidence` | Table `AssessmentEvidences` (NIS-08) : évaluation (FK, cascade), exigence, `TargetType`, `TargetId`, `Reference`, `Title` recopiés, `Content` (NIS-25 : état de la découverte figé, type `discovery`, sans cible ; vide pour un lien), `CreatedBy`, `CreatedAt` ; unique par (évaluation, exigence, type, cible) |
| `AssessmentNextDate` | `Assessments.NextAssessmentDate` (NIS-16), nulle pour l'existant : fixée à la prochaine validation |
| `ProblemReopenActionApproval` | `Problems.ReopenReason` (PRB-10) ; `Actions.ApprovalRequestedAt`, `ApprovalRequestedBy` (PRB-25), `ChangeId`, `ChangeReference` (PRB-27) ; colonnes nulles |
| `CiVerification` | `ConfigurationItems.LastVerifiedAt`, `ConfigurationItems.LastVerifiedBy` (CFG-15), nulles pour l'existant |
| `ImprovementSourcePriority` | `Improvements.Source` (« Suggestion » pour l'existant, CSI-10), `Improvements.Value`, `Improvements.Effort` (CSI-12) |
| `Comments` | Table `Comments` (SOC-24) : `TargetType`, `TargetId` (comme un lien), `Visibility` (`Public` ou `Note`), `Body` (4 000), `Author`, `AuthorDisplayName`, `CreatedAt` ; index sur (`TargetType`, `TargetId`) |
| `AssessmentReferentialVersion` | `Assessments.ReferentialVersion` (les évaluations existantes reçoivent la version embarquée, ReCyF v2.5) et `Assessments.FrozenRequirementsJson` (NIS-18) |
| `ProblemOwner` | `Problems` passe sur le socle `Record` : colonnes `OwnerType`, `OwnerId`, `OwnerDisplayName` (gestionnaire du problème, PRB-21) |
| `Perimeters` | Tables `Perimeters` (nom unique, description, suppression douce) et `PerimeterAssignments` (principal AD utilisateur ou groupe, rôle Manager ou User ; unique par périmètre, principal et rôle) ; périmètre « Organisation » (Id 1) créé ; colonne `PerimeterId` (FK, index, défaut 1) sur `Problems` et chaque table de pratique : l'existant est rattaché à « Organisation » ([périmètres](perimetres.md), PER-10) |
| `AuditJournal` | Table `AuditEntries` du journal d'audit (SOC-20) : type et identifiant de l'enregistrement, référence recopiée, action, champ, ancienne et nouvelle valeur, motif, auteur, date ; index sur (type, identifiant) et sur la date |
| `OptionalFeatures` | Table `OptionalFeatures` (clé de la fonctionnalité, activée ou non, date et auteur du dernier changement, OPT-01) ; colonne `AuditEntries.Origin` (30 caractères, « Saisie » pour les lignes existantes, OPT-08) |
| `FeatureEvents` | Table `FeatureEvents` du fil des fonctionnalités optionnelles (numéro croissant, type, type et identifiant de l'enregistrement, périmètre, date), index sur la date pour la purge (OPT-12) |
| `FeatureSettings` | Colonne `OptionalFeatures.SettingsJson` : réglages propres d'une fonctionnalité en JSON, nulle tant que l'Admin n'a rien réglé (OPT-02, TRI-13) |
| `LanguageModelSettings` | Table `LanguageModelSettings` : réglages du modèle de langage, une seule ligne (activé, emplacement, adresse, modèle, clé chiffrée par le coffre, délai, taille maximale d'une réponse, confirmation d'un modèle hébergé) (OPT-20, OPT-22, OPT-23) |
| `LanguageModelCall` | Table `LanguageModelCalls` : trace de chaque appel au modèle de langage (fonctionnalité, tâche, modèle, emplacement, version des consignes, empreinte SHA-256 de l'entrée pseudonymisée, durée, issue, essais, réponses écartées, motif), sans l'invite ni la réponse ; index sur la date et sur (fonctionnalité, date) ; purgée après 90 jours (OPT-27) |
| `AssistedCmdbAnalysis` | Table `AssistedCmdbAnalyses` : analyse de la CMDB assistée (périmètre, tâches, CI choisis ou tout le périmètre, statut En file, En cours, Terminée ou En échec, motif, CI analysés, propositions faites et écartées, auteur, dates, dernier compte rendu) ; index unique filtré : une seule analyse active par périmètre (CMA-01) |
| `NamingConvention` | Table `NamingConventions` : convention de nommage d'un type de CI (type unique, description, exemples un par ligne, auteur et date du dernier changement), transmise au modèle par la tâche Renommer (CMA-04) |
| `DiscoveryJobAssistedCmdb` | Colonne `DiscoveryJobs.AssistedCmdb` (booléen, faux par défaut) : option « Analyser avec la CMDB assistée » d'une tâche de découverte, qui déclenche l'aide au sas à sa fin (CMA-08) |
| `Proposals` | Tables `Proposals` (fonctionnalité, cible, périmètre, champ, valeurs avant et proposée, motifs, enregistrements cités en JSON, confiance, statut, valeur retenue, décision ; index sur la cible et le statut) et `ProposalCounts` (comptes mensuels par fonctionnalité et par champ, clé composée) (OPT-14, OPT-15, OPT-17) |
| `ProbableOutages` | Tables `ProbableOutages` (panne probable signalée par le tri assisté : fonctionnalité, périmètre, lien, service, motif, dates de formation, de mise à jour et de fermeture ; index sur la fermeture) et `ProbableOutageMembers` (incidents du groupe, clé composée, supprimés avec leur incident ou leur groupe) (TRI-07) |
| `PersonalTokens` | Table `PersonalTokens` : jetons d'accès personnels du serveur MCP (nom, empreinte `Hash` du jeton, jamais le jeton ; compte et nom affiché, rôle et groupes lus à la dernière vérification, `CheckedAt` ; création, expiration, dernière utilisation, révocation et son auteur ; index unique sur l'empreinte, index sur le compte) (MCP-03, MCP-04) |
| `NisConfigurableReferential` | Colonnes `SecurityRequirements.Level` (niveau, nul pour les exigences existantes) et `Retired` (exigence retirée du référentiel, faux par défaut) ; table `ReferentialStates`, une ligne : référentiel importé ou embarqué, `Version`, `EmbeddedVersion`, auteur et date de l'import (NIS-26, NIS-27) |
| `InventoryAgents` | Colonne `Perimeters.AgentIntervalHours` (fréquence des rapports des agents, 24 heures pour les périmètres existants, CFG-61) ; tables `AgentEnrollmentTokens` (jeton d'enrôlement d'un périmètre : nom, empreinte unique, expiration, utilisations permises et faites, révocation, auteur) et `DiscoveryAgents` (agent enrôlé : périmètre, nom d'hôte, système, version, empreinte du secret, jeton d'origine, enrôlement, dernier rapport, actif lié, révocation ; index sur le périmètre et le nom d'hôte) (CFG-58 à CFG-62) |
| `AssessmentEvidenceContent` | Colonne `AssessmentEvidences.Content` (texte, nulle) : contenu figé d'une preuve calculée, l'état de la découverte, vide pour un lien (NIS-25) |
| `OrganisationSettings` | Table `OrganisationSettings`, une ligne (ORG-01) : identité (`Name`, `ShortName`, `LoginMessage`, `SupportEmail`, `SupportPhone`, `SupportUrl`, ORG-03, ORG-06) ; fuseau de l'organisation (`TimeZone`, nom IANA), calendrier ouvré par défaut (`DefaultWorkingDays`, `DefaultOpeningTime`, `DefaultClosingTime`, `DefaultHolidays`), heure du résumé quotidien (`DigestTime`) ; la ligne est créée au démarrage avec `Discovery:TimeZone`, sinon `Europe/Paris` ([ORG-10](organisation.md)) |
| `OrganisationLogo` | Table `OrganisationLogos`, une ligne par thème (`Theme` : `clair` ou `sombre`, clé) : contenu (`Content`, bytea, 512 Ko au plus), type lu sur la signature (`ContentType` : `image/png` ou `image/webp`), dimensions, empreinte (`Hash`, la version servie au navigateur), auteur et date ; gardés en base, le stockage S3 étant facultatif ([ORG-05](organisation.md)) |
| `AssistedDraftingRequests` | Table `AssistedDraftingRequests` (RED-04) : demande de brouillon de la rédaction assistée (tâche, type et identifiant de la fiche, périmètre, statut Demandée, En cours, Terminée ou En échec, motif, brouillon déposé, brouillons écartés par schéma et par fait absent, demandeur et ses droits à la demande — portée globale, rôles par périmètre et groupes en JSON, RED-03 —, dates, dernier compte rendu) ; index unique filtré : une seule demande ouverte par tâche et par fiche ; index sur le demandeur et la date (limite par heure). `Proposals.After` passe en `text` (brouillon d'article ou de revue, OPT-14) ; colonnes `Proposals.RequestedBy` et `Proposals.RequestId` (brouillon vu et décidé par son seul demandeur, RED-09) |
| `CartographyResilience` | Cartographie et résilience (F19, étape 1) : `Services.RtoHours` et `RpoHours` (RTO et RPO cibles, CAR-04) ; fiche de reconstruction d'un CI (`ConfigurationItems.RebuildHours` en `numeric(7,1)`, `RecoverySite`, `ProcedureArticleId`, `RebuildAutomation`, `AutomationTool`, `RebuildConfidence`, CAR-15) ; table `RestorationTests` (CAR-17 : CI, jour du test, résultat Réussi ou Échoué, commentaire, auteur et date ; suppression en cascade avec le CI, index CI et jour). Le type de CI « Données » et les relations *Possède*, *Lit*, *Écrit* sont des valeurs, sans colonne (CAR-02, CAR-03) |
| `ReconstructionCapacityTargets` | Table `ReconstructionCapacityTargets` (SCM-35) : objectif d'indice de capacité de reconstruction d'un périmètre (`PerimeterId`, unique ; `Index`, de 1 à 100 ; `DueOn`, l'échéance ; auteur et date) ; suppression en cascade avec le périmètre. Première migration générée par l'outil d'EF Core 11 : `AppDbContextModelSnapshot.cs` est réécrit dans sa nouvelle forme, sans autre changement du modèle |
| `ReconstructionCapacitySnapshots` | Table `ReconstructionCapacitySnapshots` (SCM-32) : relevé hebdomadaire de la capacité de reconstruction, une ligne par service En service et par semaine (`WeekOf`, le lundi ; `ServiceId`, `ServiceReference` et `ServiceTitle` copiés, sans clé étrangère : le relevé survit au service ; `Criticality`, `PerimeterId`, `Perimeters` en `integer[]`, les périmètres dont l'indice compte le service ; `Level`, `RtoHours`, `EstimatedHours` en `numeric(9,1)`, `FormulaVersion`, `TakenAt`) ; index unique semaine et service. Les lignes ne se modifient pas |
| `ContinuityExercises` | Exercices de reprise et de crise (F20, étape 2a) : table `ContinuityExercises` sur le socle des processus (référence `EXE-AAAA-NNNN` unique, périmètre, statut, organisateur dans `OwnerId`, scénario dans `Description`) avec `Type`, `Format`, `ScenarioKind`, `PlannedOn`, `Objectives`, `CancellationReason` (SCM-01, SCM-09) ; `ExerciseParticipants` (utilisateur ou groupe, unique par exercice, SCM-04) et `ExerciseServices` (service visé, unique par exercice, SCM-03), supprimés en cascade avec l'exercice ; un service supprimé quitte les exercices |
| `ExerciseSteps` | Table `ExerciseSteps` (SCM-12) : étapes du plan d'exécution d'une Reprise mesurée — exercice (cascade), CI (`ConfigurationItemId`, mis à null si le CI est supprimé ; null pour une action libre) et son périmètre (`CiPerimeterId`), titre, vague, rang, cycle, durée prévue en `numeric(7,1)`, procédure et site de secours recopiés de la fiche de reconstruction, intervenant, statut, motif de mise hors champ, `ServiceIds` et `Prerequisites` en `integer[]` ; index exercice, vague et rang |
| `ExerciseRealization` | Réalisation d'un exercice (SCM-05, SCM-06) : colonnes `ContinuityExercises.PerformedOn`, `DurationHours` en `numeric(7,1)` et `Result` ; `ExerciseServices.RecoveryHours` et `DataLossHours` en `numeric(7,1)` ; `ExerciseParticipants.Present` ; `ExerciseSteps.TestRecorded` (test de restauration enregistré ou non), toutes nulles pour l'existant |
| `ExerciseFindings` | Table `ExerciseFindings` (SCM-07) : constats d'un exercice (texte, gravité Mineur ou Majeur, auteur et date) et leur suite (`FollowUp` : Amélioration, Problème, Changement ou Accepté ; enregistrement relié par `LinkedType`, `LinkedId` et `LinkedReference` ; `AcceptanceReason`), supprimés en cascade avec l'exercice ; colonne `ContinuityExercises.Feedback`, le retour d'expérience (SCM-08) |
| `ExerciseConduct` | Conduite en direct (SCM-13, SCM-15) : colonnes `ContinuityExercises.StartedAt` (T0) et `EndedAt` ; `ExerciseSteps.StartedAt`, `EndedAt`, `Attempts` (0 pour l'existant), `FinishedBy`, `AddedDuringOperation` et `BeforePrerequisites` (faux pour l'existant) ; table `ExerciseLogEntries` (journal d'une opération : instant, nature, texte de 2 000 caractères, auteur, entrée automatique ou non ; cascade avec l'exercice, index exercice et instant) |
| `ExerciseOperation` | Reprise des services et saisie après coup (SCM-14, SCM-18) : colonnes `ExerciseServices.RecoveredAt`, `RecoveredBy`, `RecoveredByDisplayName`, `RecoveredAs` (titre auquel la reprise est prononcée), `Partial`, `RecoveryComment`, `RestoredAt` (remise en état), `NotRecovered`, `NotRecoveredReason`, `EnteredAfterwards` ; `ContinuityExercises.StartEnteredAfterwards`, `ExerciseSteps.EnteredAfterwards`, `ExerciseLogEntries.EnteredAfterwards` (faux pour l'existant) |
| `ExerciseActivation` | Activation réelle (SCM-16) : colonne `ContinuityExercises.IncidentId`, l'incident majeur d'origine (clé étrangère, mise à null si l'incident est supprimé ; index) |
| `ContinuitySettings` | Réglages de la continuité (SCM-27) : table `ContinuitySettings`, une ligne (`DurationGapPercent`, `OfflineKitDays`, `FeedbackDays`, `ProofCriticality`, `FourEyes`, auteur et date), absente tant que l'Admin n'a rien réglé : les valeurs par défaut valent alors ; colonnes `ExerciseSteps.MeasuredHours` en `numeric(7,1)`, `DurationReview` (À revoir, Retenue, Écartée) et `DurationReviewedBy` (SCM-17) ; `ExerciseServices.EstimatedHours` en `numeric(9,1)` et `EstimateIncomplete`, l'estimation relevée à la réalisation (SCM-20) |
| `ProofConfirmations` | Table `ProofConfirmations` (SCM-37) : attestations « preuve maintenue » d'un service éprouvé (service, instant, auteur, motif de 500 caractères) ; cascade avec le service, index service et instant |
| `PreparationPoints` | Table `PreparationPoints` (SCM-40) : points de préparation (position, référence, thème, intitulé, description, origine, sensible, actif) ; les 27 points du guide de l'ANSSI semés, identifiants 1 à 27, la séquence recalée après eux |
| `PreparationStates` | Table `PreparationStates` (SCM-41) : état d'un point dans un périmètre (état, motif, responsable, mention de 500 caractères, articles reliés en `integer[]`, date de revue) ; une ligne par périmètre et par point, cascade avec l'un et l'autre. Colonne `ContinuitySettings.OwnPreparationPerimeters` (`integer[]`, vide par défaut) |
| `OfflineKitExports` | Table `OfflineKitExports` (SCM-42) : productions du dossier hors ligne (périmètre, instant, auteur), jamais le fichier ; cascade avec le périmètre, index périmètre et instant |
| `ItilModules` | Les dix tables des autres processus et des liens (`ItemLinks`, `Incidents`, `ServiceRequests`, `Changes`, `ConfigurationItems`, `CiRelationships`, `Services`, `Agreements`, `KnowledgeArticles`, `Improvements`) ; aucune modification des tables existantes |

**Reprise d'une base créée par `EnsureCreated`** (installations antérieures, sans
historique) : au démarrage, si `__EFMigrationsHistory` n'existe pas mais que `Problems`
existe, l'API inscrit `Initial` comme appliquée — et `ItilModules` si `Incidents` existe
aussi —, puis applique les migrations restantes. Les données sont conservées.

Faire évoluer le modèle : [exploitation § Évolutions de schéma](exploitation.md#évolutions-de-schéma).

## Entités — module Gestion des problèmes

Source : `backend/Modules/ProblemManagement/Models/Entities.cs`.

```mermaid
erDiagram
    Problem ||--o{ RcaAnalysis : "est analysé par"
    Problem ||--o{ CorrectiveAction : "est traité par"
    CorrectiveAction ||--|{ RaciAssignment : "est affectée via"
```

| `DbSet` | Entité | Table |
|---|---|---|
| `Problems` | `Problem` | `Problems` |
| `Analyses` | `RcaAnalysis` | `Analyses` |
| `Actions` | `CorrectiveAction` | `Actions` |
| `RaciAssignments` | `RaciAssignment` | `RaciAssignments` |

### Problem

| Champ | Type | Règle |
|---|---|---|
| `Reference` | texte (20) | **unique** (index) — `PRB-AAAA-NNNN` |
| *Colonnes du socle* | | `Problem` dérive de `Record` depuis la migration `ProblemOwner` : périmètre, responsable AD (`OwnerType`, `OwnerId`, `OwnerDisplayName` = gestionnaire du problème, PRB-21), traçabilité ([socle](#entités--socle-commun-des-processus)) |
| `Title` | texte (200) | |
| `Description` | texte | |
| `Status` | texte (30) | `Nouveau`, `En analyse`, `Erreur connue`, `Résolu`, `Clos` |
| `Impact` | texte (10) | `Faible`, `Moyen`, `Élevé` |
| `Urgency` | texte (10) | `Faible`, `Moyenne`, `Élevée` |
| `Priority` | texte (10) | `P1`…`P4`, **dérivée** impact × urgence |
| `Category`, `AffectedService` | texte (100 / 150) | |
| `CreatedBy`, `CreatedByDisplayName` | texte (100 / 200) | `sAMAccountName` et nom AD du déclarant |
| `KnownErrorWorkaround` | texte, nullable | contournement (erreur connue) |
| `RootCause` | texte, nullable | cause racine **validée** |
| `CreatedAt`, `UpdatedAt` | horodatage UTC | |
| `ClosedAt` | horodatage UTC, nullable | posé au passage à `Clos` — base du MTTR |
| `ClosureCode` | texte (30), nullable | `Corrigé`, `Erreur connue acceptée`, `Doublon`, `Non retenu` — exigé à la clôture, effacé à la réouverture (PRB-13) |
| `ResolvedAt` | horodatage UTC, nullable | posé à l'entrée en `Résolu`, effacé au retour en analyse (PRB-14) |

### RcaAnalysis

| Champ | Type | Règle |
|---|---|---|
| `ProblemId` | FK → `Problem` | cascade |
| `Method` | texte (20) | `FIVE_WHYS`, `ISHIKAWA`, `FTA` |
| `DataJson` | texte (JSON) | structure propre à la méthode, voir ci-dessous |
| `Conclusion` | texte, nullable | cause racine identifiée par l'analyse |
| `CreatedBy`, `CreatedAt`, `UpdatedAt` | | |

### CorrectiveAction

| Champ | Type | Règle |
|---|---|---|
| `ProblemId` | FK → `Problem` | cascade |
| `Title` (200), `Description` | texte | |
| `Status` | texte (20) | `À faire`, `En cours`, `Terminée`, `Annulée` |
| `DueDate` | horodatage, nullable | échéance — base du calcul de retard |
| `CompletedAt` | horodatage, nullable | posé au passage à `Terminée` |
| `CreatedBy`, `CreatedAt` | | |

### RaciAssignment

| Champ | Type | Règle |
|---|---|---|
| `CorrectiveActionId` | FK → `CorrectiveAction` | cascade |
| `Role` | texte (1) | `R`, `A`, `C`, `I` |
| `AssigneeType` | texte (10) | `User` ou `Group` |
| `AssigneeId` | texte (200) | `sAMAccountName` (utilisateur) ou `cn` (groupe AD) |
| `AssigneeDisplayName` | texte (250) | nom d'affichage au moment de l'affectation |

Les identités sont des **chaînes AD**, sans table d'utilisateurs : un renommage dans l'AD
n'est pas répercuté sur les enregistrements existants.

### Suppressions

En cascade : `Problem` → `RcaAnalysis` et `CorrectiveAction` → `RaciAssignment`.

## Formats JSON des analyses (`DataJson`)

Le JSON permet d'ajouter une méthodologie sans évolution de schéma.

- **5 Pourquoi** : `{ "problem": "...", "whys": ["...", ...], "rootCause": "..." }`
- **Ishikawa (6M)** : `{ "categories": { "Méthode": ["..."], ... }, "rootCause": "..." }`
- **FTA** : arbre récursif `{ "root": { "label": "...", "gate": "OR|AND", "children": [...] }, "rootCause": "..." }`

## Entités — socle commun des processus

Les entités des autres processus dérivent de `Record` (`backend/Core/Records/Record.cs`,
classe non mappée) : chaque processus a sa table, avec ces colonnes communes.

| Champ | Type | Règle |
|---|---|---|
| `Reference` | texte (20) | **unique** (index par table) — `XXX-AAAA-NNNN` |
| `Title` | texte (200) | obligatoire ; porte le *nom* pour un CI ou un service |
| `Description` | texte | |
| `Status` | texte (30) | liste fermée propre au processus ([règles métier](regles-metier.md#5-règles-communes-aux-processus)) |
| `OwnerType`, `OwnerId`, `OwnerDisplayName` | texte (10 / 200 / 250), nullable | responsable AD : `User` ou `Group` |
| `CreatedBy`, `CreatedByDisplayName` | texte (100 / 200) | |
| `CreatedAt`, `UpdatedAt` | horodatage UTC | |
| `PerimeterId` | entier, FK → `Perimeters` (suppression refusée), index | périmètre de l'enregistrement, « Organisation » (1) par défaut ([PER-04, PER-10](perimetres.md)) ; aussi sur `Problems` |

### Tables des processus

| Table (entité) | Préfixe | Colonnes propres |
|---|---|---|
| `Incidents` (`Incident`) | INC | `ResolutionCode`, `FirstResponseAt`, `ReopenCount`, `ReopenReason`, `ResolutionDueAt`, `OccurredAt`, `FirstContactResolution`, `OwnerChanged`, `Impact`, `Urgency`, `Priority` (dérivée), `Category`, `AffectedService`, `IsMajor`, `Resolution`, `ResolvedAt`, `ClosedAt` |
| `ServiceRequests` (`ServiceRequest`) | REQ | `RejectionReason`, `RequestedItem`, `RequestedFor`, `RequestedForDisplayName`, `DueDate`, `ApprovedBy`, `ApprovedAt`, `FulfilledAt`, `ClosedAt`, `CancelledAt` |
| `Changes` (`Change`) | CHG | `RejectionReason`, `ChangeType`, `Risk`, `PlannedStart`, `PlannedEnd`, `ImplementationPlan`, `BackoutPlan`, `Outcome`, `AuthorizedBy`, `AuthorizedAt`, `ClosedAt` |
| `ConfigurationItems` (`ConfigurationItem`) | CI | `CiType`, `Environment`, `Location`, `LastVerifiedAt`, `LastVerifiedBy`, `IpAddress`, `MacAddress`, `OperatingSystem` ; portefeuille applicatif (`AppCode`…`AppLifecycle`) et actifs matériels (`Vendor`…`EndOfSupport`) : [§ 3 de la pratique](processus/gestion-de-la-configuration.md#3-données) ; fiche de reconstruction (`RebuildHours`…`RebuildConfidence`, [CAR-15](cartographie-et-resilience.md#33-reconstruction)) ; tests de restauration dans `RestorationTests` (CAR-17) |
| `Services` (`ItService`) | SVC | `Criticality`, `ServiceHours` ; `RtoHours`, `RpoHours` (cibles de continuité, [CAR-04](cartographie-et-resilience.md#31-modèle-et-carte)) |
| `Agreements` (`ServiceLevelAgreement`) | SLA | `ServiceId` (FK → `Services`, cascade), `Customer`, `AvailabilityTarget` (décimal 5,2), `ResolutionHoursP1`…`P4`, `ValidFrom`, `ValidTo`, `ReviewDate` |
| `KnowledgeArticles` (`KnowledgeArticle`) | KB | `ArticleType`, `Content` (Markdown), `Keywords`, `ReviewDate`, `PublishedBy`, `PublishedAt`, `SubmittedAt`, `SubmittedBy`, `LastReviewedAt`, `LastReviewedBy`, `ArchiveRequestedAt`, `ArchiveRequestedBy`, `ArchiveRequestReason` |
| `Improvements` (`Improvement`) | AMI | `Source`, `Value`, `Effort`, `AbandonReason`, `Step` (1–7), `Priority`, `Benefit`, `Baseline`, `Target`, `Outcome`, `DueDate`, `ValidatedBy`, `ValidatedAt`, `CompletedAt`, `RequirementCode` (NIS-15) |
| `Assessments` (`Assessment`) | EVA | `EntityCategory` (Entité importante, Entité essentielle), `ValidatedBy`, `ValidatedAt`, `ReferentialVersion` (texte 100), `FrozenRequirementsJson` (exigences figées à la validation, NIS-18) |
| `Projects` (`Project`) | PRJ | `Method`, `Components` (liste séparée par des virgules), `StartDate`, `TargetEndDate`, `Budget`, `ActualCost` (décimal 14,2), business case (`Justification`, `ExpectedBenefits`, `ExpectedCosts`, `MajorRisks`), tolérances (`ToleranceDays`, `ToleranceCostPercent` décimal 6,2, `ToleranceScope`, `ToleranceQuality`), `ValidatedBy`, `ValidatedAt`, `AbandonReason`, `ClosedAt` |

```mermaid
erDiagram
    ConfigurationItem ||--o{ CiRelationship : "source"
    ConfigurationItem ||--o{ CiRelationship : "cible"
    ItService ||--o{ ServiceLevelAgreement : "est couvert par"
    SecurityObjective ||--o{ SecurityRequirement : "décline"
    Assessment ||--o{ AssessmentResponse : "contient"
    SecurityRequirement ||--o{ AssessmentResponse : "est évaluée par"
```

- **Référentiel NIS 2** (migration `ComplianceAssessment`) : `SecurityObjectives` (`Id` =
  numéro 1 à 20, `Title`, `Pillar`) et `SecurityRequirements` (`Code` unique, `ObjectiveId`,
  `Theme`, `ForImportant`, `ForEssential`, `IsoControls`, `Order`, `Text`, `TextImportedAt`),
  alignées au démarrage sur les CSV embarqués sans écraser `Text`
  ([ADR-0012](../decisions/adr-0012-referentiel-nis2-structure-versionnee-texte-importe.md)).
  `AssessmentResponses` : `AssessmentId` (cascade), `RequirementId`, `Score` (0–3, null si
  non applicable), `NotApplicable`, `Justification`, `UpdatedBy`, `UpdatedAt` ; une réponse
  par exigence et par évaluation.

- **Composants d'un projet** (migration `ProjectManagement`) : chaque table porte `ProjectId`
  (FK → `Projects`, cascade), `CreatedAt`, `CreatedBy`. `ProjectPhases` (`Kind` Phase ou
  Étape, `Name`, `Order`, `PlannedStart`, `PlannedEnd`, `Status`, `ApprovedBy`, `ApprovedAt`),
  `Milestones` (`Name`, `PhaseId`, `DueDate`, `AchievedAt`), `Deliverables` (`Name`,
  `Description`, `PhaseId`, `DueDate`, `Status`, `ValidatedBy`, `ValidatedAt`), `Sprints`
  (`Name`, `Goal`, `StartDate`, `EndDate`, `Status`), `WorkItems` (`Type`, `Title`,
  `Description`, `AcceptanceCriteria`, `Points`, `Rank`, `SprintId` indexé, `Status`,
  `AssigneeId`, `AssigneeDisplayName`, `CompletedAt`), `ProjectRisks` (`Title`,
  `Description`, `Probability`, `Impact`, `Response`, `OwnerDisplayName`, `Status` ; la
  criticité est calculée, pas stockée), `ProjectIssues` (`Type`, `Title`, `Description`,
  `Severity`, `Status`, `Resolution`, `ClosedAt`).
- **`CiRelationships`** : `SourceId`, `TargetId` (FK → `ConfigurationItems`, cascade des deux
  côtés), `Type` (`Dépend de`, `Héberge`, `Fait partie de`, `Se connecte à`).
- **Découverte** (migration `CmdbDiscovery`, [§ 3.5 de la pratique](processus/gestion-de-la-configuration.md#35-découverte-et-sas-de-staging)) :
  `DiscoveredAssets` (`MatchedCiId` FK → `ConfigurationItems` mise à null à sa suppression,
  `JobId` FK → `DiscoveryJobs` mise à null ; index sur périmètre et statut),
  `DiscoveryJobs` (`CredentialId` FK → `DiscoveryCredentials`, suppression refusée tant
  qu'une tâche l'utilise), `DiscoveryCredentials` (`EncryptedSecret` : `v1:` puis nonce,
  étiquette et chiffré AES-256-GCM en base64, jamais exposé), `EndOfLifeRules` (`Product`
  unique, `EndOfSupport`, `Notes`).
- **`SearchPassages`** (socle, `backend/Core/Search/SearchPassage.cs`, migration `SearchIndex`) :
  index **dérivé** de la recherche hybride, reconstructible, jamais saisi. `SourceType`,
  `SourceId`, `Reference`, `Title`, `Status`, `Ordinal`, `Text` (passage de 800 caractères
  au plus), `Embedding` (`real[]`, vecteur normalisé de 1024 dimensions, null sans service
  d'embeddings), `EmbeddingModel`, `SearchVector` (colonne **générée** par PostgreSQL :
  `to_tsvector('french_unaccent', …)` sur titre et texte, index GIN ; configuration copiée de `french`, extension
  `unaccent` avant `french_stem`, migration `SearchUnaccent`, #937), `IndexedAt` ; hors du modèle EF,
  `EmbeddingVector` (`vector(1024)`, colonne **générée** depuis `Embedding`, `NULL` pour une
  autre dimension, index HNSW `vector_cosine_ops` ; extension `vector`, migration `Pgvector`)
  ([recherche](recherche.md), [ADR-0013](../decisions/adr-0013-recherche-hybride-service-embeddings-separe.md),
  [ADR-0022](../decisions/adr-0022-pgvector-similarite-dans-postgresql.md)).
- **`ItemLinks`** (socle, `backend/Core/Links/ItemLink.cs`) : `FromType`, `FromId`, `ToType`,
  `ToId`, `CreatedBy`, `CreatedAt`. Types : `problem`, `incident`, `request`, `change`, `ci`,
  `service`, `agreement`, `article`, `improvement`, `assessment`, `project`. Pas de clé étrangère (une extrémité
  peut appartenir à n'importe quelle table) : les liens d'un enregistrement sont supprimés
  avec lui par l'API, et un lien orphelin est ignoré à la lecture. Index sur
  (`FromType`, `FromId`) et (`ToType`, `ToId`).
- Les dates saisies sans fuseau sont lues en UTC (`Dates.Utc`) : les colonnes sont en `timestamptz`.

## Ajouter les entités d'un module

1. Déclarer les entités dans `backend/Modules/<Processus>/Models/` (dérivées de `Record` pour un processus).
2. Ajouter les `DbSet`, l'index unique de la référence et la configuration (`OnModelCreating`) dans `AppDbContext`.
3. Déclarer les **DTO de réponse** dans `Models/Views.cs` (`XxxView.From(entité)`) : l'API ne renvoie jamais une entité
   ([ADR-0016](../decisions/adr-0016-reponses-de-l-api-en-dto.md) ; `EntityGuard` le refuse à l'exécution). Un nouveau
   champ n'est exposé qu'en l'ajoutant à la vue ; l'instantané `openapi-reponses.json` se met à jour avec
   `UPDATE_OPENAPI_SNAPSHOT=1 dotnet test`.
4. Documenter les tables ici.
