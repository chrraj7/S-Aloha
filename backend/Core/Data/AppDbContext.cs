using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Audit;
using Tafarina.Api.Core.Comments;
using Tafarina.Api.Core.Notifications;
using Tafarina.Api.Core.Links;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Core.Search;
using Tafarina.Api.Modules.ChangeEnablement;
using Tafarina.Api.Modules.ComplianceAssessment;
using Tafarina.Api.Modules.ContinualImprovement;
using Tafarina.Api.Modules.IncidentManagement;
using Tafarina.Api.Modules.KnowledgeManagement;
using Tafarina.Api.Modules.ProblemManagement;
using Tafarina.Api.Modules.ProjectManagement;
using Tafarina.Api.Modules.ServiceConfigurationManagement;
using Tafarina.Api.Modules.ServiceLevelManagement;
using Tafarina.Api.Modules.ServiceRequestManagement;

namespace Tafarina.Api.Core.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    // Socle
    public DbSet<ItemLink> ItemLinks => Set<ItemLink>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<NotificationRead> NotificationReads => Set<NotificationRead>();
    public DbSet<SearchPassage> SearchPassages => Set<SearchPassage>();
    public DbSet<Perimeter> Perimeters => Set<Perimeter>();
    public DbSet<PerimeterAssignment> PerimeterAssignments => Set<PerimeterAssignment>();
    public DbSet<Administration.LastLogin> LastLogins => Set<Administration.LastLogin>();
    public DbSet<Administration.DuplicateDismissal> DuplicateDismissals => Set<Administration.DuplicateDismissal>();
    public DbSet<Platform.MailSettings> MailSettings => Set<Platform.MailSettings>();
    public DbSet<Features.LanguageModelSettings> LanguageModelSettings => Set<Features.LanguageModelSettings>();
    public DbSet<Features.LanguageModelCall> LanguageModelCalls => Set<Features.LanguageModelCall>();
    public DbSet<AssistedCmdbAnalysis> AssistedCmdbAnalyses => Set<AssistedCmdbAnalysis>();
    public DbSet<Features.AssistedDraftingRequest> AssistedDraftingRequests => Set<Features.AssistedDraftingRequest>();
    public DbSet<NamingConvention> NamingConventions => Set<NamingConvention>();
    public DbSet<Notifications.MailPreference> MailPreferences => Set<Notifications.MailPreference>();
    public DbSet<Attachments.Attachment> Attachments => Set<Attachments.Attachment>();
    public DbSet<Platform.StorageSettings> StorageSettings => Set<Platform.StorageSettings>();
    // ORG-01, ORG-10 à ORG-18 : réglages de l'organisation, une seule ligne (ADR-0029).
    public DbSet<Organisation.OrganisationSettings> OrganisationSettings => Set<Organisation.OrganisationSettings>();
    // ORG-05 : logos de l'organisation, un par thème.
    public DbSet<Organisation.OrganisationLogo> OrganisationLogos => Set<Organisation.OrganisationLogo>();
    public DbSet<Features.OptionalFeature> OptionalFeatures => Set<Features.OptionalFeature>();
    public DbSet<Auth.PersonalToken> PersonalTokens => Set<Auth.PersonalToken>();
    public DbSet<Features.FeatureEvent> FeatureEvents => Set<Features.FeatureEvent>();
    public DbSet<Features.Proposal> Proposals => Set<Features.Proposal>();
    public DbSet<Modules.IncidentManagement.ProbableOutage> ProbableOutages => Set<Modules.IncidentManagement.ProbableOutage>();
    public DbSet<Features.ProposalCount> ProposalCounts => Set<Features.ProposalCount>();
    public DbSet<Itil.Category> Categories => Set<Itil.Category>();
    // Gestion des problèmes
    public DbSet<Problem> Problems => Set<Problem>();
    public DbSet<RcaAnalysis> Analyses => Set<RcaAnalysis>();
    public DbSet<CorrectiveAction> Actions => Set<CorrectiveAction>();
    public DbSet<RaciAssignment> RaciAssignments => Set<RaciAssignment>();
    // Gestion des incidents, des demandes, habilitation des changements
    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<ServiceRequest> ServiceRequests => Set<ServiceRequest>();
    public DbSet<Change> Changes => Set<Change>();
    // Configuration des services
    public DbSet<ConfigurationItem> ConfigurationItems => Set<ConfigurationItem>();
    public DbSet<CiRelationship> CiRelationships => Set<CiRelationship>();
    public DbSet<RestorationTest> RestorationTests => Set<RestorationTest>();
    // Découverte automatique et sas de staging (CFG-40 à CFG-47)
    public DbSet<DiscoveredAsset> DiscoveredAssets => Set<DiscoveredAsset>();
    public DbSet<DiscoveryJob> DiscoveryJobs => Set<DiscoveryJob>();
    public DbSet<DiscoveryCredential> DiscoveryCredentials => Set<DiscoveryCredential>();
    public DbSet<EndOfLifeRule> EndOfLifeRules => Set<EndOfLifeRule>();
    public DbSet<DiscoveredSoftware> DiscoveredSoftware => Set<DiscoveredSoftware>();
    public DbSet<SshHostKey> SshHostKeys => Set<SshHostKey>();
    public DbSet<AgentEnrollmentToken> AgentEnrollmentTokens => Set<AgentEnrollmentToken>();
    public DbSet<DiscoveryAgent> DiscoveryAgents => Set<DiscoveryAgent>();
    public DbSet<RelationProposal> RelationProposals => Set<RelationProposal>();
    public DbSet<Modules.ServiceConfigurationManagement.Discovery.MacVendor> MacVendors => Set<Modules.ServiceConfigurationManagement.Discovery.MacVendor>();
    // Niveaux de service
    public DbSet<ItService> Services => Set<ItService>();
    public DbSet<ServiceLevelAgreement> Agreements => Set<ServiceLevelAgreement>();
    // Connaissances, amélioration continue
    public DbSet<KnowledgeArticle> KnowledgeArticles => Set<KnowledgeArticle>();
    public DbSet<KnowledgeArticleVersion> KnowledgeArticleVersions => Set<KnowledgeArticleVersion>();
    public DbSet<KnowledgeFeedback> KnowledgeFeedbacks => Set<KnowledgeFeedback>();
    public DbSet<Improvement> Improvements => Set<Improvement>();
    public DbSet<Modules.RegulatoryNotifications.RegulatoryNotification> RegulatoryNotifications => Set<Modules.RegulatoryNotifications.RegulatoryNotification>();
    // Conformité NIS 2
    public DbSet<SecurityObjective> SecurityObjectives => Set<SecurityObjective>();
    public DbSet<SecurityRequirement> SecurityRequirements => Set<SecurityRequirement>();
    public DbSet<ReferentialState> ReferentialStates => Set<ReferentialState>();
    public DbSet<Assessment> Assessments => Set<Assessment>();
    public DbSet<AssessmentResponse> AssessmentResponses => Set<AssessmentResponse>();
    public DbSet<AssessmentEvidence> AssessmentEvidences => Set<AssessmentEvidence>();
    public DbSet<AgreementReview> AgreementReviews => Set<AgreementReview>();
    public DbSet<RequestCatalogItem> RequestCatalogItems => Set<RequestCatalogItem>();
    public DbSet<RequestCatalogTask> RequestCatalogTasks => Set<RequestCatalogTask>();
    public DbSet<RequestTask> RequestTasks => Set<RequestTask>();
    public DbSet<ChangeApproval> ChangeApprovals => Set<ChangeApproval>();
    public DbSet<ChangeFreeze> ChangeFreezes => Set<ChangeFreeze>();
    public DbSet<StandardChangeModel> StandardChangeModels => Set<StandardChangeModel>();
    // Gestion de projet
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectPhase> ProjectPhases => Set<ProjectPhase>();
    public DbSet<Milestone> Milestones => Set<Milestone>();
    public DbSet<Deliverable> Deliverables => Set<Deliverable>();
    public DbSet<Sprint> Sprints => Set<Sprint>();
    public DbSet<WorkItem> WorkItems => Set<WorkItem>();
    public DbSet<ProjectRisk> ProjectRisks => Set<ProjectRisk>();
    public DbSet<ProjectIssue> ProjectIssues => Set<ProjectIssue>();
    // SCM-35 : objectif d'indice de capacité de reconstruction, un par périmètre.
    public DbSet<Modules.ServiceContinuityManagement.ReconstructionCapacityTarget> ReconstructionCapacityTargets => Set<Modules.ServiceContinuityManagement.ReconstructionCapacityTarget>();
    // SCM-01 à SCM-04 : exercices de reprise et de crise, leurs participants et leurs services visés.
    public DbSet<Modules.ServiceContinuityManagement.ContinuityExercise> ContinuityExercises => Set<Modules.ServiceContinuityManagement.ContinuityExercise>();
    public DbSet<Modules.ServiceContinuityManagement.ExerciseParticipant> ExerciseParticipants => Set<Modules.ServiceContinuityManagement.ExerciseParticipant>();
    public DbSet<Modules.ServiceContinuityManagement.ExerciseService> ExerciseServices => Set<Modules.ServiceContinuityManagement.ExerciseService>();
    // SCM-12 : étapes du plan d'exécution d'une Reprise mesurée.
    public DbSet<Modules.ServiceContinuityManagement.ExerciseStep> ExerciseSteps => Set<Modules.ServiceContinuityManagement.ExerciseStep>();
    // SCM-37 : attestations « preuve maintenue » d'un service éprouvé.
    public DbSet<Modules.ServiceContinuityManagement.ProofConfirmation> ProofConfirmations => Set<Modules.ServiceContinuityManagement.ProofConfirmation>();
    // SCM-27 : réglages de la pratique, une seule ligne.
    public DbSet<Modules.ServiceContinuityManagement.ContinuitySettings> ContinuitySettings => Set<Modules.ServiceContinuityManagement.ContinuitySettings>();
    /// <summary>SCM-40 : points de préparation, les 27 du guide de l'ANSSI semés à la migration.</summary>
    public DbSet<Modules.ServiceContinuityManagement.PreparationPoint> PreparationPoints => Set<Modules.ServiceContinuityManagement.PreparationPoint>();
    /// <summary>SCM-42 : productions du dossier de reconstruction hors ligne (périmètre, instant, auteur).</summary>
    public DbSet<Modules.ServiceContinuityManagement.OfflineKitExport> OfflineKitExports => Set<Modules.ServiceContinuityManagement.OfflineKitExport>();
    /// <summary>SCM-41 : état d'un point de préparation dans un périmètre qui tient sa préparation.</summary>
    public DbSet<Modules.ServiceContinuityManagement.PreparationState> PreparationStates => Set<Modules.ServiceContinuityManagement.PreparationState>();
    // SCM-15 : journal d'une opération.
    public DbSet<Modules.ServiceContinuityManagement.ExerciseLogEntry> ExerciseLogEntries => Set<Modules.ServiceContinuityManagement.ExerciseLogEntry>();
    // SCM-07 : constats d'un exercice et leurs suites.
    public DbSet<Modules.ServiceContinuityManagement.ExerciseFinding> ExerciseFindings => Set<Modules.ServiceContinuityManagement.ExerciseFinding>();
    // SCM-32 : relevés hebdomadaires de la capacité de reconstruction, une ligne par service et par semaine.
    public DbSet<Modules.ServiceContinuityManagement.ReconstructionCapacitySnapshot> ReconstructionCapacitySnapshots => Set<Modules.ServiceContinuityManagement.ReconstructionCapacitySnapshot>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Problem>().HasIndex(p => p.Reference).IsUnique();
        b.Entity<Auth.PersonalToken>().HasIndex(t => t.Hash).IsUnique();   // MCP-03 : un jeton se retrouve par son empreinte
        b.Entity<Auth.PersonalToken>().HasIndex(t => t.Username);
        b.Entity<Problem>().HasMany(p => p.Analyses).WithOne(a => a.Problem!)
            .HasForeignKey(a => a.ProblemId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Problem>().HasMany(p => p.Actions).WithOne(a => a.Problem!)
            .HasForeignKey(a => a.ProblemId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<CorrectiveAction>().HasMany(a => a.Raci).WithOne(r => r.Action!)
            .HasForeignKey(r => r.CorrectiveActionId).OnDelete(DeleteBehavior.Cascade);

        // Référence unique : c'est l'index qui départage deux créations simultanées.
        b.Entity<Incident>().HasIndex(x => x.Reference).IsUnique();
        b.Entity<ServiceRequest>().HasIndex(x => x.Reference).IsUnique();
        b.Entity<Change>().HasIndex(x => x.Reference).IsUnique();
        b.Entity<ConfigurationItem>().HasIndex(x => x.Reference).IsUnique();
        // CFG-16 : attributs par type, une colonne jsonb.
        b.Entity<ConfigurationItem>().Property(x => x.Attributes).HasColumnType("jsonb")
            .HasConversion(
                v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                v => System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new(),
                new Microsoft.EntityFrameworkCore.ChangeTracking.ValueComparer<Dictionary<string, string>>(
                    (a, b) => a!.Count == b!.Count && !a.Except(b).Any(),
                    v => v.Aggregate(0, (h, kv) => HashCode.Combine(h, kv.Key, kv.Value)),
                    v => new Dictionary<string, string>(v)));
        b.Entity<ItService>().HasIndex(x => x.Reference).IsUnique();
        b.Entity<ServiceLevelAgreement>().HasIndex(x => x.Reference).IsUnique();
        b.Entity<KnowledgeArticle>().HasIndex(x => x.Reference).IsUnique();
        b.Entity<Improvement>().HasIndex(x => x.Reference).IsUnique();
        // DRG-03 : une déclaration par régime et par incident ; supprimer l'incident emporte ses déclarations.
        b.Entity<Modules.RegulatoryNotifications.RegulatoryNotification>().HasIndex(x => x.Reference).IsUnique();
        b.Entity<Modules.RegulatoryNotifications.RegulatoryNotification>().HasIndex(x => new { x.IncidentId, x.Regime }).IsUnique();
        b.Entity<Modules.RegulatoryNotifications.RegulatoryNotification>().HasOne(x => x.Incident).WithMany()
            .HasForeignKey(x => x.IncidentId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Assessment>().HasIndex(x => x.Reference).IsUnique();
        b.Entity<Project>().HasIndex(x => x.Reference).IsUnique();
        b.Entity<Project>().Property(x => x.Budget).HasPrecision(14, 2);
        b.Entity<Project>().Property(x => x.ActualCost).HasPrecision(14, 2);
        b.Entity<Project>().Property(x => x.ToleranceCostPercent).HasPrecision(6, 2);
        // Éléments d'un projet : supprimés avec lui ; le score d'un risque est calculé.
        ConfigurePart<ProjectPhase>(b); ConfigurePart<Milestone>(b); ConfigurePart<Deliverable>(b);
        ConfigurePart<Sprint>(b); ConfigurePart<WorkItem>(b); ConfigurePart<ProjectRisk>(b); ConfigurePart<ProjectIssue>(b);
        b.Entity<ProjectRisk>().Ignore(r => r.Score);
        b.Entity<WorkItem>().HasIndex(w => w.SprintId);

        // Le numéro de l'objectif (1 à 20) est son identifiant : pas de séquence.
        b.Entity<SecurityObjective>().Property(o => o.Id).ValueGeneratedNever();
        b.Entity<SecurityObjective>().HasMany(o => o.Requirements).WithOne(r => r.Objective!)
            .HasForeignKey(r => r.ObjectiveId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<SecurityRequirement>().HasIndex(r => r.Code).IsUnique();
        b.Entity<ReferentialState>().Property(s => s.Id).ValueGeneratedNever();
        b.Entity<Assessment>().HasMany(a => a.Responses).WithOne(r => r.Assessment!)
            .HasForeignKey(r => r.AssessmentId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<AssessmentResponse>().HasOne(r => r.Requirement).WithMany()
            .HasForeignKey(r => r.RequirementId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<AssessmentResponse>().HasIndex(r => new { r.AssessmentId, r.RequirementId }).IsUnique();
        // NIS-08 : preuves supprimées avec l'évaluation ; une même preuve une fois par exigence.
        b.Entity<AssessmentEvidence>().HasOne(x => x.Assessment).WithMany()
            .HasForeignKey(x => x.AssessmentId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<AssessmentEvidence>().HasIndex(x => new { x.AssessmentId, x.RequirementId, x.TargetType, x.TargetId }).IsUnique();

        b.Entity<ConfigurationItem>().HasMany(c => c.Outgoing).WithOne(r => r.Source!)
            .HasForeignKey(r => r.SourceId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<ConfigurationItem>().HasMany(c => c.Incoming).WithOne(r => r.Target!)
            .HasForeignKey(r => r.TargetId).OnDelete(DeleteBehavior.Cascade);
        // Identifiants de rapprochement (CFG-41) et unicités contrôlées par l'API (CFG-43, CFG-44).
        b.Entity<ConfigurationItem>().HasIndex(c => c.SerialNumber);
        b.Entity<ConfigurationItem>().HasIndex(c => c.MacAddress);
        b.Entity<ConfigurationItem>().HasIndex(c => c.AppCode);
        // CAR-15, CAR-17 : fiche de reconstruction et tests de restauration.
        b.Entity<ConfigurationItem>().Property(c => c.RebuildHours).HasPrecision(7, 1);
        b.Entity<RestorationTest>().HasOne(t => t.ConfigurationItem).WithMany().HasForeignKey(t => t.ConfigurationItemId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<RestorationTest>().HasIndex(t => new { t.ConfigurationItemId, t.TestedOn });
        b.Entity<RestorationTest>().HasIndex(t => t.ExerciseStepId);   // SCM-18 : le test d'une étape corrigée après la fin
        // SCM-35 : un objectif par périmètre, qui part avec lui.
        b.Entity<Modules.ServiceContinuityManagement.ReconstructionCapacityTarget>().HasOne(t => t.Perimeter).WithMany()
            .HasForeignKey(t => t.PerimeterId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Modules.ServiceContinuityManagement.ReconstructionCapacityTarget>().HasIndex(t => t.PerimeterId).IsUnique();
        // SCM-01 à SCM-04 : participants et services visés partent avec l'exercice ; un service supprimé quitte les exercices.
        b.Entity<Modules.ServiceContinuityManagement.ContinuityExercise>().HasIndex(x => x.Reference).IsUnique();
        b.Entity<Modules.ServiceContinuityManagement.ContinuityExercise>().HasMany(x => x.Participants).WithOne().HasForeignKey(p => p.ExerciseId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Modules.ServiceContinuityManagement.ContinuityExercise>().HasMany(x => x.Services).WithOne().HasForeignKey(s => s.ExerciseId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Modules.ServiceContinuityManagement.ExerciseParticipant>().HasIndex(p => new { p.ExerciseId, p.PrincipalType, p.PrincipalId }).IsUnique();
        b.Entity<Modules.ServiceContinuityManagement.ExerciseService>().HasOne(s => s.Service).WithMany().HasForeignKey(s => s.ServiceId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Modules.ServiceContinuityManagement.ExerciseService>().HasIndex(s => new { s.ExerciseId, s.ServiceId }).IsUnique();
        // SCM-12 : les étapes partent avec l'exercice ; celle d'un CI supprimé reste, sans lui. Durée prévue comme celle d'un CI (CAR-15).
        b.Entity<Modules.ServiceContinuityManagement.ExerciseStep>().HasOne<Modules.ServiceContinuityManagement.ContinuityExercise>().WithMany().HasForeignKey(s => s.ExerciseId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Modules.ServiceContinuityManagement.ExerciseStep>().HasOne<ConfigurationItem>().WithMany().HasForeignKey(s => s.ConfigurationItemId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<Modules.ServiceContinuityManagement.ExerciseStep>().HasIndex(s => new { s.ExerciseId, s.Wave, s.Position });
        b.Entity<Modules.ServiceContinuityManagement.ExerciseStep>().Property(s => s.PlannedHours).HasPrecision(7, 1);
        // SCM-16 : une activation réelle garde son incident d'origine ; l'incident supprimé, elle reste, sans lui.
        b.Entity<Modules.ServiceContinuityManagement.ContinuityExercise>().HasOne<Incident>().WithMany().HasForeignKey(x => x.IncidentId).OnDelete(DeleteBehavior.SetNull);
        // SCM-37 : les attestations partent avec le service.
        b.Entity<Modules.ServiceContinuityManagement.ProofConfirmation>().HasOne<ItService>().WithMany().HasForeignKey(c => c.ServiceId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Modules.ServiceContinuityManagement.ProofConfirmation>().HasIndex(c => new { c.ServiceId, c.ConfirmedAt });
        // SCM-40 : la structure des 27 points du guide « Préparer la remédiation » (ANSSI), sans son texte.
        b.Entity<Modules.ServiceContinuityManagement.OfflineKitExport>().HasOne<Perimeter>().WithMany().HasForeignKey(x => x.PerimeterId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Modules.ServiceContinuityManagement.OfflineKitExport>().HasIndex(x => new { x.PerimeterId, x.ProducedAt });
        b.Entity<Modules.ServiceContinuityManagement.PreparationState>().HasOne<Perimeter>().WithMany().HasForeignKey(s => s.PerimeterId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Modules.ServiceContinuityManagement.PreparationState>().HasOne<Modules.ServiceContinuityManagement.PreparationPoint>().WithMany().HasForeignKey(s => s.PointId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Modules.ServiceContinuityManagement.PreparationState>().HasIndex(s => new { s.PerimeterId, s.PointId }).IsUnique();
        b.Entity<Modules.ServiceContinuityManagement.PreparationPoint>().HasData(Modules.ServiceContinuityManagement.PreparationPoints.Seed());
        // SCM-15 : le journal part avec l'exercice.
        b.Entity<Modules.ServiceContinuityManagement.ExerciseLogEntry>().HasOne<Modules.ServiceContinuityManagement.ContinuityExercise>().WithMany().HasForeignKey(l => l.ExerciseId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Modules.ServiceContinuityManagement.ExerciseLogEntry>().HasIndex(l => new { l.ExerciseId, l.At });
        // SCM-07 : les constats partent avec l'exercice.
        b.Entity<Modules.ServiceContinuityManagement.ExerciseFinding>().HasOne<Modules.ServiceContinuityManagement.ContinuityExercise>().WithMany().HasForeignKey(f => f.ExerciseId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Modules.ServiceContinuityManagement.ExerciseFinding>().HasIndex(f => f.ExerciseId);
        // SCM-05 : durées en heures, une décimale.
        b.Entity<Modules.ServiceContinuityManagement.ExerciseStep>().Property(s => s.MeasuredHours).HasPrecision(7, 1);
        b.Entity<Modules.ServiceContinuityManagement.ExerciseService>().Property(s => s.EstimatedHours).HasPrecision(9, 1);
        b.Entity<Modules.ServiceContinuityManagement.ContinuityExercise>().Property(x => x.DurationHours).HasPrecision(7, 1);
        b.Entity<Modules.ServiceContinuityManagement.ExerciseService>().Property(s => s.RecoveryHours).HasPrecision(7, 1);
        b.Entity<Modules.ServiceContinuityManagement.ExerciseService>().Property(s => s.DataLossHours).HasPrecision(7, 1);
        // SCM-32 : un relevé par service et par semaine ; la durée estimée comme celle d'un CI (CAR-15).
        b.Entity<Modules.ServiceContinuityManagement.ReconstructionCapacitySnapshot>().HasIndex(s => new { s.WeekOf, s.ServiceId }).IsUnique();
        b.Entity<Modules.ServiceContinuityManagement.ReconstructionCapacitySnapshot>().Property(s => s.EstimatedHours).HasPrecision(9, 1);
        // Sas de staging : un CI supprimé rend ses actifs au rapprochement ; un identifiant
        // utilisé par une tâche ne se supprime pas (l'API le refuse avant, 409).
        b.Entity<DiscoveredAsset>().HasOne(a => a.MatchedCi).WithMany().HasForeignKey(a => a.MatchedCiId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<DiscoveredAsset>().HasOne<DiscoveryJob>().WithMany().HasForeignKey(a => a.JobId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<DiscoveredAsset>().HasIndex(a => new { a.PerimeterId, a.Status });
        b.Entity<DiscoveredAsset>().Ignore(a => a.Unknown);
        b.Entity<DiscoveryJob>().HasOne(j => j.Credential).WithMany().HasForeignKey(j => j.CredentialId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<EndOfLifeRule>().HasIndex(r => r.Product).IsUnique();
        b.Entity<DiscoveredAsset>().HasMany(a => a.Software).WithOne().HasForeignKey(s => s.AssetId).OnDelete(DeleteBehavior.Cascade);
        // REQ-24 : tâches du modèle et de la demande, supprimées avec eux.
        b.Entity<RequestCatalogItem>().HasMany(x => x.Tasks).WithOne().HasForeignKey(t => t.CatalogItemId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<RequestTask>().HasOne<ServiceRequest>().WithMany().HasForeignKey(t => t.RequestId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<SshHostKey>().HasIndex(k => new { k.PerimeterId, k.Protocol, k.Host, k.Port }).IsUnique();
        b.Entity<AgentEnrollmentToken>().HasIndex(t => t.Hash).IsUnique();
        b.Entity<DiscoveryAgent>().HasIndex(a => new { a.PerimeterId, a.Hostname });
        b.Entity<RelationProposal>().HasOne(r => r.SourceAsset).WithMany().HasForeignKey(r => r.SourceAssetId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<RelationProposal>().HasOne(r => r.TargetAsset).WithMany().HasForeignKey(r => r.TargetAssetId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<RelationProposal>().HasIndex(r => new { r.SourceAssetId, r.TargetAssetId, r.Type }).IsUnique();
        b.Entity<ItService>().HasMany(s => s.Agreements).WithOne(a => a.Service!)
            .HasForeignKey(a => a.ServiceId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<ServiceLevelAgreement>().Property(a => a.AvailabilityTarget).HasPrecision(5, 2);
        b.Entity<ServiceLevelAgreement>().Property(a => a.ComplianceTarget).HasPrecision(5, 2);
        // SLM-10 : service du catalogue ; supprimer un service garde le libellé recopié.
        b.Entity<Incident>().HasOne<ItService>().WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.SetNull);
        // KB-15, KB-13 : versions publiées et votes, supprimés avec l'article ; un vote par lecteur.
        b.Entity<KnowledgeArticleVersion>().HasOne<KnowledgeArticle>().WithMany().HasForeignKey(v => v.ArticleId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<KnowledgeArticleVersion>().HasIndex(v => new { v.ArticleId, v.Version }).IsUnique();
        b.Entity<KnowledgeFeedback>().HasOne<KnowledgeArticle>().WithMany().HasForeignKey(f => f.ArticleId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<KnowledgeFeedback>().HasIndex(f => new { f.ArticleId, f.Username }).IsUnique();
        // INC-16 : incident parent ; supprimer le parent détache ses enfants.
        b.Entity<Incident>().HasOne<Incident>().WithMany().HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<Problem>().HasOne<ItService>().WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<ServiceRequest>().HasOne<ItService>().WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.SetNull);
        // REQ-20 : modèle de la demande ; un service supprimé ne supprime pas le modèle.
        b.Entity<ServiceRequest>().HasOne<RequestCatalogItem>().WithMany().HasForeignKey(x => x.CatalogItemId).OnDelete(DeleteBehavior.Restrict);
        // CHG-20, CHG-26 : décisions du CAB supprimées avec le changement ; un modèle utilisé ne se supprime pas.
        b.Entity<ChangeApproval>().HasOne<Change>().WithMany().HasForeignKey(x => x.ChangeId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<ChangeApproval>().HasIndex(x => new { x.ChangeId, x.Approver }).IsUnique();
        b.Entity<Change>().HasOne<StandardChangeModel>().WithMany().HasForeignKey(x => x.StandardModelId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<RequestCatalogItem>().HasOne<ItService>().WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.SetNull);

        // Index de recherche (ADR-0013) : plein texte généré par PostgreSQL sur le titre et le
        // passage, index GIN. #937 : configuration « french_unaccent » (copie de « french »,
        // `unaccent` avant `french_stem`, créée par la migration SearchUnaccent) : « acces reseau »
        // trouve « accès réseau ».
        // pgvector (ADR-0022) : la similarité des vecteurs est calculée dans PostgreSQL.
        b.HasPostgresExtension("vector");
        b.HasPostgresExtension("unaccent");
        b.Entity<SearchPassage>()
            .HasGeneratedTsVectorColumn(p => p.SearchVector, HybridSearch.TextConfig, p => new { p.Title, p.Text })
            .HasIndex(p => p.SearchVector).HasMethod("GIN");
        b.Entity<SearchPassage>().HasIndex(p => new { p.SourceType, p.SourceId });

        // Périmètres (PER-01, PER-02, PER-10) : « Organisation » existe toujours et reçoit
        // les enregistrements antérieurs ; chaque enregistrement le référence (suppression
        // d'un périmètre rattaché refusée).
        b.Entity<Perimeter>().HasIndex(p => p.Name).IsUnique();
        b.Entity<Perimeter>().HasData(new Perimeter
        {
            Id = Perimeter.DefaultId, Name = Perimeter.DefaultName,
            Description = "Périmètre par défaut : toute l'organisation.",
            CreatedAt = new DateTime(2026, 10, 12, 0, 0, 0, DateTimeKind.Utc), CreatedBy = "système"
        });
        b.Entity<PerimeterAssignment>().HasOne(a => a.Perimeter).WithMany()
            .HasForeignKey(a => a.PerimeterId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<PerimeterAssignment>().HasIndex(a => new { a.PerimeterId, a.PrincipalType, a.PrincipalId, a.Role }).IsUnique();
        foreach (var type in b.Model.GetEntityTypes().Select(t => t.ClrType)
                     .Where(t => typeof(IHasPerimeter).IsAssignableFrom(t)).ToList())
        {
            b.Entity(type).HasOne(typeof(Perimeter)).WithMany().HasForeignKey(nameof(IHasPerimeter.PerimeterId))
                .OnDelete(DeleteBehavior.Restrict);
            b.Entity(type).HasIndex(nameof(IHasPerimeter.PerimeterId));
        }
        // #957 : chaque registre se lit du plus récent au plus ancien, dans les périmètres de l'utilisateur ; sans ces index,
        // chaque page triait et filtrait la table entière.
        foreach (var type in b.Model.GetEntityTypes().Select(t => t.ClrType)
                     .Where(t => typeof(Records.Record).IsAssignableFrom(t)).ToList())
        {
            b.Entity(type).HasIndex(nameof(Records.Record.CreatedAt));
            b.Entity(type).HasIndex(nameof(Records.Record.PerimeterId), nameof(Records.Record.CreatedAt));
        }

        b.Entity<Administration.DuplicateDismissal>().HasIndex(d => new { d.Type, d.FirstId, d.SecondId }).IsUnique();
        // SOC-25 : pièces jointes d'un enregistrement.
        b.Entity<Attachments.Attachment>().HasIndex(a => new { a.TargetType, a.TargetId });
        // ADM-60, ADM-61 : une seule ligne de réglages chacun, saisie par l'Admin.
        b.Entity<Platform.MailSettings>().Property(s => s.Id).ValueGeneratedNever();
        // OPT-20 : une seule ligne de réglages du modèle de langage.
        b.Entity<Features.LanguageModelSettings>().Property(s => s.Id).ValueGeneratedNever();
        // OPT-27 : purge par date, compteurs par fonctionnalité sur une période.
        b.Entity<Features.LanguageModelCall>().HasIndex(c => c.At);
        b.Entity<Features.LanguageModelCall>().HasIndex(c => new { c.Feature, c.At });
        // CMA-01 : une seule analyse active (en file ou en cours) par périmètre, même sous deux lancements simultanés.
        b.Entity<AssistedCmdbAnalysis>().HasIndex(a => a.PerimeterId).IsUnique().HasFilter("\"Status\" IN ('En file', 'En cours')");
        b.Entity<AssistedCmdbAnalysis>().HasIndex(a => new { a.PerimeterId, a.Id });
        // RED-04 : une seule demande de brouillon ouverte par tâche et par fiche ; les demandes d'un utilisateur (limite par heure).
        b.Entity<Features.AssistedDraftingRequest>().HasIndex(r => new { r.Task, r.TargetType, r.TargetId }).IsUnique()
            .HasFilter("\"Status\" IN ('Demandée', 'En cours')");
        b.Entity<Features.AssistedDraftingRequest>().HasIndex(r => new { r.RequestedBy, r.RequestedAt });
        // CMA-04 : une convention par type de CI.
        b.Entity<NamingConvention>().HasIndex(n => n.CiType).IsUnique();
        b.Entity<Platform.StorageSettings>().Property(s => s.Id).ValueGeneratedNever();
        b.Entity<Organisation.OrganisationSettings>().Property(s => s.Id).ValueGeneratedNever();
        b.Entity<Organisation.OrganisationLogo>().HasKey(l => l.Theme);
        b.Entity<Features.FeatureEvent>().HasIndex(e => e.At);   // OPT-12 : purge par date
        b.Entity<Features.Proposal>().HasIndex(p => new { p.TargetType, p.TargetId, p.Status });
        b.Entity<Features.ProposalCount>().HasKey(c => new { c.Month, c.Feature, c.Field });
        // TRI-07 : membres d'une panne probable ; supprimés avec leur incident ou leur groupe.
        b.Entity<Modules.IncidentManagement.ProbableOutageMember>().ToTable("ProbableOutageMembers").HasKey(m => new { m.OutageId, m.IncidentId });
        b.Entity<Modules.IncidentManagement.ProbableOutageMember>().HasIndex(m => m.IncidentId);
        b.Entity<Modules.IncidentManagement.ProbableOutage>().HasMany(o => o.Members).WithOne().HasForeignKey(m => m.OutageId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Modules.IncidentManagement.ProbableOutageMember>().HasOne<Modules.IncidentManagement.Incident>().WithMany()
            .HasForeignKey(m => m.IncidentId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Modules.IncidentManagement.ProbableOutage>().HasIndex(o => o.ClosedAt);
        b.Entity<Itil.Category>().HasIndex(c => new { c.Practice, c.Name }).IsUnique();
        b.Entity<ItemLink>().HasIndex(l => new { l.FromType, l.FromId });
        b.Entity<ItemLink>().HasIndex(l => new { l.ToType, l.ToId });
        b.Entity<AuditEntry>().HasIndex(a => new { a.EntityType, a.EntityId });
        b.Entity<Comment>().HasIndex(c => new { c.TargetType, c.TargetId });
        b.Entity<Notification>().HasIndex(n => new { n.RecipientType, n.RecipientId, n.CreatedAt });
        b.Entity<Notification>().HasIndex(n => n.CreatedAt);
        b.Entity<NotificationRead>().HasKey(r => new { r.NotificationId, r.User });
        b.Entity<AuditEntry>().HasIndex(a => a.At);
    }

    private static void ConfigurePart<T>(ModelBuilder b) where T : ProjectPart =>
        b.Entity<T>().HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
}
