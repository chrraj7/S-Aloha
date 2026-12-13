using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Audit;
using SAloha.Api.Core.Comments;
using SAloha.Api.Core.Notifications;
using SAloha.Api.Core.Links;
using SAloha.Api.Core.Perimeters;
using SAloha.Api.Core.Search;
using SAloha.Api.Modules.ChangeEnablement;
using SAloha.Api.Modules.ComplianceAssessment;
using SAloha.Api.Modules.ContinualImprovement;
using SAloha.Api.Modules.IncidentManagement;
using SAloha.Api.Modules.KnowledgeManagement;
using SAloha.Api.Modules.ProblemManagement;
using SAloha.Api.Modules.ProjectManagement;
using SAloha.Api.Modules.ServiceConfigurationManagement;
using SAloha.Api.Modules.ServiceLevelManagement;
using SAloha.Api.Modules.ServiceRequestManagement;

namespace SAloha.Api.Core.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    // Base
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
    // ORG-01, ORG-10 to ORG-18: settings of the organisation, a single row (ADR-0029).
    public DbSet<Organisation.OrganisationSettings> OrganisationSettings => Set<Organisation.OrganisationSettings>();
    // ORG-05: logos of the organisation, one per theme.
    public DbSet<Organisation.OrganisationLogo> OrganisationLogos => Set<Organisation.OrganisationLogo>();
    public DbSet<Features.OptionalFeature> OptionalFeatures => Set<Features.OptionalFeature>();
    public DbSet<Auth.PersonalToken> PersonalTokens => Set<Auth.PersonalToken>();
    public DbSet<Features.FeatureEvent> FeatureEvents => Set<Features.FeatureEvent>();
    public DbSet<Features.Proposal> Proposals => Set<Features.Proposal>();
    public DbSet<Modules.IncidentManagement.ProbableOutage> ProbableOutages => Set<Modules.IncidentManagement.ProbableOutage>();
    public DbSet<Features.ProposalCount> ProposalCounts => Set<Features.ProposalCount>();
    public DbSet<Itil.Category> Categories => Set<Itil.Category>();
    // Problem management
    public DbSet<Problem> Problems => Set<Problem>();
    public DbSet<RcaAnalysis> Analyses => Set<RcaAnalysis>();
    public DbSet<CorrectiveAction> Actions => Set<CorrectiveAction>();
    public DbSet<RaciAssignment> RaciAssignments => Set<RaciAssignment>();
    // Incident management, service request management, change enablement
    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<ServiceRequest> ServiceRequests => Set<ServiceRequest>();
    public DbSet<Change> Changes => Set<Change>();
    // Service configuration
    public DbSet<ConfigurationItem> ConfigurationItems => Set<ConfigurationItem>();
    public DbSet<CiRelationship> CiRelationships => Set<CiRelationship>();
    public DbSet<RestorationTest> RestorationTests => Set<RestorationTest>();
    // Automatic discovery and staging area (CFG-40 to CFG-47)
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
    // Service levels
    public DbSet<ItService> Services => Set<ItService>();
    public DbSet<ServiceLevelAgreement> Agreements => Set<ServiceLevelAgreement>();
    // Knowledge, continual improvement
    public DbSet<KnowledgeArticle> KnowledgeArticles => Set<KnowledgeArticle>();
    public DbSet<KnowledgeArticleVersion> KnowledgeArticleVersions => Set<KnowledgeArticleVersion>();
    public DbSet<KnowledgeFeedback> KnowledgeFeedbacks => Set<KnowledgeFeedback>();
    public DbSet<Improvement> Improvements => Set<Improvement>();
    public DbSet<Modules.RegulatoryNotifications.RegulatoryNotification> RegulatoryNotifications => Set<Modules.RegulatoryNotifications.RegulatoryNotification>();
    // NIS 2 compliance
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
    // Project management
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectPhase> ProjectPhases => Set<ProjectPhase>();
    public DbSet<Milestone> Milestones => Set<Milestone>();
    public DbSet<Deliverable> Deliverables => Set<Deliverable>();
    public DbSet<Sprint> Sprints => Set<Sprint>();
    public DbSet<WorkItem> WorkItems => Set<WorkItem>();
    public DbSet<ProjectRisk> ProjectRisks => Set<ProjectRisk>();
    public DbSet<ProjectIssue> ProjectIssues => Set<ProjectIssue>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Problem>().HasIndex(p => p.Reference).IsUnique();
        b.Entity<Auth.PersonalToken>().HasIndex(t => t.Hash).IsUnique();   // MCP-03: a token is found by its hash
        b.Entity<Auth.PersonalToken>().HasIndex(t => t.Username);
        b.Entity<Problem>().HasMany(p => p.Analyses).WithOne(a => a.Problem!)
            .HasForeignKey(a => a.ProblemId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Problem>().HasMany(p => p.Actions).WithOne(a => a.Problem!)
            .HasForeignKey(a => a.ProblemId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<CorrectiveAction>().HasMany(a => a.Raci).WithOne(r => r.Action!)
            .HasForeignKey(r => r.CorrectiveActionId).OnDelete(DeleteBehavior.Cascade);

        // Unique reference: the index settles two simultaneous creations.
        b.Entity<Incident>().HasIndex(x => x.Reference).IsUnique();
        b.Entity<ServiceRequest>().HasIndex(x => x.Reference).IsUnique();
        b.Entity<Change>().HasIndex(x => x.Reference).IsUnique();
        b.Entity<ConfigurationItem>().HasIndex(x => x.Reference).IsUnique();
        // CFG-16: attributes per type, one jsonb column.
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
        // DRG-03: one notification per regime and per incident; deleting the incident takes its notifications with it.
        b.Entity<Modules.RegulatoryNotifications.RegulatoryNotification>().HasIndex(x => x.Reference).IsUnique();
        b.Entity<Modules.RegulatoryNotifications.RegulatoryNotification>().HasIndex(x => new { x.IncidentId, x.Regime }).IsUnique();
        b.Entity<Modules.RegulatoryNotifications.RegulatoryNotification>().HasOne(x => x.Incident).WithMany()
            .HasForeignKey(x => x.IncidentId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Assessment>().HasIndex(x => x.Reference).IsUnique();
        b.Entity<Project>().HasIndex(x => x.Reference).IsUnique();
        b.Entity<Project>().Property(x => x.Budget).HasPrecision(14, 2);
        b.Entity<Project>().Property(x => x.ActualCost).HasPrecision(14, 2);
        b.Entity<Project>().Property(x => x.ToleranceCostPercent).HasPrecision(6, 2);
        // Elements of a project: deleted with it; the score of a risk is computed.
        ConfigurePart<ProjectPhase>(b); ConfigurePart<Milestone>(b); ConfigurePart<Deliverable>(b);
        ConfigurePart<Sprint>(b); ConfigurePart<WorkItem>(b); ConfigurePart<ProjectRisk>(b); ConfigurePart<ProjectIssue>(b);
        b.Entity<ProjectRisk>().Ignore(r => r.Score);
        b.Entity<WorkItem>().HasIndex(w => w.SprintId);

        // The number of the objective (1 to 20) is its identifier: no sequence.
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
        // NIS-08: evidence deleted with the assessment; the same evidence once per requirement.
        b.Entity<AssessmentEvidence>().HasOne(x => x.Assessment).WithMany()
            .HasForeignKey(x => x.AssessmentId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<AssessmentEvidence>().HasIndex(x => new { x.AssessmentId, x.RequirementId, x.TargetType, x.TargetId }).IsUnique();

        b.Entity<ConfigurationItem>().HasMany(c => c.Outgoing).WithOne(r => r.Source!)
            .HasForeignKey(r => r.SourceId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<ConfigurationItem>().HasMany(c => c.Incoming).WithOne(r => r.Target!)
            .HasForeignKey(r => r.TargetId).OnDelete(DeleteBehavior.Cascade);
        // Reconciliation identifiers (CFG-41) and uniqueness checked by the API (CFG-43, CFG-44).
        b.Entity<ConfigurationItem>().HasIndex(c => c.SerialNumber);
        b.Entity<ConfigurationItem>().HasIndex(c => c.MacAddress);
        b.Entity<ConfigurationItem>().HasIndex(c => c.AppCode);
        // CAR-15, CAR-17: rebuild record and restore tests.
        b.Entity<ConfigurationItem>().Property(c => c.RebuildHours).HasPrecision(7, 1);
        b.Entity<RestorationTest>().HasOne(t => t.ConfigurationItem).WithMany().HasForeignKey(t => t.ConfigurationItemId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<RestorationTest>().HasIndex(t => new { t.ConfigurationItemId, t.TestedOn });
        // Staging area: a deleted CI gives its assets back to reconciliation; a credential used by
        // a task is not deleted (the API refuses it before, 409).
        b.Entity<DiscoveredAsset>().HasOne(a => a.MatchedCi).WithMany().HasForeignKey(a => a.MatchedCiId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<DiscoveredAsset>().HasOne<DiscoveryJob>().WithMany().HasForeignKey(a => a.JobId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<DiscoveredAsset>().HasIndex(a => new { a.PerimeterId, a.Status });
        b.Entity<DiscoveredAsset>().Ignore(a => a.Unknown);
        b.Entity<DiscoveryJob>().HasOne(j => j.Credential).WithMany().HasForeignKey(j => j.CredentialId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<EndOfLifeRule>().HasIndex(r => r.Product).IsUnique();
        b.Entity<DiscoveredAsset>().HasMany(a => a.Software).WithOne().HasForeignKey(s => s.AssetId).OnDelete(DeleteBehavior.Cascade);
        // REQ-24: tasks of the model and of the request, deleted with them.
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
        // SLM-10: service of the catalogue; deleting a service keeps the copied label.
        b.Entity<Incident>().HasOne<ItService>().WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.SetNull);
        // KB-15, KB-13: published versions and votes, deleted with the article; one vote per reader.
        b.Entity<KnowledgeArticleVersion>().HasOne<KnowledgeArticle>().WithMany().HasForeignKey(v => v.ArticleId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<KnowledgeArticleVersion>().HasIndex(v => new { v.ArticleId, v.Version }).IsUnique();
        b.Entity<KnowledgeFeedback>().HasOne<KnowledgeArticle>().WithMany().HasForeignKey(f => f.ArticleId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<KnowledgeFeedback>().HasIndex(f => new { f.ArticleId, f.Username }).IsUnique();
        // INC-16: parent incident; deleting the parent detaches its children.
        b.Entity<Incident>().HasOne<Incident>().WithMany().HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<Problem>().HasOne<ItService>().WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<ServiceRequest>().HasOne<ItService>().WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.SetNull);
        // REQ-20: model of the request; a deleted service does not delete the model.
        b.Entity<ServiceRequest>().HasOne<RequestCatalogItem>().WithMany().HasForeignKey(x => x.CatalogItemId).OnDelete(DeleteBehavior.Restrict);
        // CHG-20, CHG-26: CAB decisions deleted with the change; a model in use is not deleted.
        b.Entity<ChangeApproval>().HasOne<Change>().WithMany().HasForeignKey(x => x.ChangeId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<ChangeApproval>().HasIndex(x => new { x.ChangeId, x.Approver }).IsUnique();
        b.Entity<Change>().HasOne<StandardChangeModel>().WithMany().HasForeignKey(x => x.StandardModelId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<RequestCatalogItem>().HasOne<ItService>().WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.SetNull);

        // Search index (ADR-0013): "english" full text generated by PostgreSQL on the title and
        // the passage, GIN index (RAG-05; "french" in the French edition).
        // pgvector (ADR-0022): the similarity of the vectors is computed in PostgreSQL.
        b.HasPostgresExtension("vector");
        b.Entity<SearchPassage>()
            .HasGeneratedTsVectorColumn(p => p.SearchVector, "english", p => new { p.Title, p.Text })
            .HasIndex(p => p.SearchVector).HasMethod("GIN");
        b.Entity<SearchPassage>().HasIndex(p => new { p.SourceType, p.SourceId });

        // Perimeters (PER-01, PER-02, PER-10): "Organisation" always exists and receives the
        // earlier records; each record references it (deletion of a perimeter that has records
        // attached refused).
        b.Entity<Perimeter>().HasIndex(p => p.Name).IsUnique();
        b.Entity<Perimeter>().HasData(new Perimeter
        {
            Id = Perimeter.DefaultId, Name = Perimeter.DefaultName,
            Description = "Default perimeter: the whole organisation.",
            CreatedAt = new DateTime(2026, 10, 12, 0, 0, 0, DateTimeKind.Utc), CreatedBy = "system"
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

        b.Entity<Administration.DuplicateDismissal>().HasIndex(d => new { d.Type, d.FirstId, d.SecondId }).IsUnique();
        // SOC-25: attachments of a record.
        b.Entity<Attachments.Attachment>().HasIndex(a => new { a.TargetType, a.TargetId });
        // ADM-60, ADM-61: a single settings row each, entered by the Admin.
        b.Entity<Platform.MailSettings>().Property(s => s.Id).ValueGeneratedNever();
        // OPT-20: a single settings row for the language model.
        b.Entity<Features.LanguageModelSettings>().Property(s => s.Id).ValueGeneratedNever();
        // OPT-27: purge by date, counters per feature over a period.
        b.Entity<Features.LanguageModelCall>().HasIndex(c => c.At);
        b.Entity<Features.LanguageModelCall>().HasIndex(c => new { c.Feature, c.At });
        // CMA-01: a single active analysis (queued or in progress) per perimeter, even with two simultaneous launches.
        b.Entity<AssistedCmdbAnalysis>().HasIndex(a => a.PerimeterId).IsUnique().HasFilter("\"Status\" IN ('Queued', 'In progress')");
        b.Entity<AssistedCmdbAnalysis>().HasIndex(a => new { a.PerimeterId, a.Id });
        // RED-04: a single open draft request per task and per record; the requests of a user (limit per hour).
        b.Entity<Features.AssistedDraftingRequest>().HasIndex(r => new { r.Task, r.TargetType, r.TargetId }).IsUnique()
            .HasFilter("\"Status\" IN ('Requested', 'In progress')");
        b.Entity<Features.AssistedDraftingRequest>().HasIndex(r => new { r.RequestedBy, r.RequestedAt });
        // CMA-04: one convention per CI type.
        b.Entity<NamingConvention>().HasIndex(n => n.CiType).IsUnique();
        b.Entity<Platform.StorageSettings>().Property(s => s.Id).ValueGeneratedNever();
        b.Entity<Organisation.OrganisationSettings>().Property(s => s.Id).ValueGeneratedNever();
        b.Entity<Organisation.OrganisationLogo>().HasKey(l => l.Theme);
        b.Entity<Features.FeatureEvent>().HasIndex(e => e.At);   // OPT-12: purge by date
        b.Entity<Features.Proposal>().HasIndex(p => new { p.TargetType, p.TargetId, p.Status });
        b.Entity<Features.ProposalCount>().HasKey(c => new { c.Month, c.Feature, c.Field });
        // TRI-07: members of a probable outage; deleted with their incident or their group.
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
