using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Audit;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Itil;
using SAloha.Api.Modules.IncidentManagement;
using SAloha.Api.Modules.ProblemManagement;
using SAloha.Api.Modules.ServiceConfigurationManagement;

namespace SAloha.Api.Core.Features;

/// <summary>
/// Proposal of an optional feature (OPT-14): the only write allowed to the container. It is only applied if a user
/// who has the right to change its target accepts it (OPT-15).
/// </summary>
public class Proposal
{
    public const string Open = "Open", Accepted = "Accepted", Corrected = "Corrected", Rejected = "Rejected", Expired = "Expired";

    public int Id { get; set; }
    [MaxLength(40)] public string Feature { get; set; } = "";
    [MaxLength(20)] public string TargetType { get; set; } = "";
    public int TargetId { get; set; }
    public int PerimeterId { get; set; }
    [MaxLength(40)] public string Field { get; set; } = "";
    public string? Before { get; set; }
    /// <summary>Proposed value: 2,000 characters at most, a draft of assisted drafting more (field, OPT-14).</summary>
    public string After { get; set; } = "";
    [MaxLength(1000)] public string Reasons { get; set; } = "";
    /// <summary>Records cited by the reasons, as JSON: <c>[{"type":"incident","id":12}]</c>.</summary>
    public string CitedJson { get; set; } = "[]";
    /// <summary>Indicative, never used to apply (OPT-14).</summary>
    public double? Confidence { get; set; }
    [MaxLength(20)] public string Status { get; set; } = Open;
    public string? FinalValue { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DecidedAt { get; set; }
    [MaxLength(200)] public string? DecidedBy { get; set; }
    /// <summary>
    /// RED-09: draft of assisted drafting — account of its requester (lower case), the only one to see and decide it,
    /// and its request. Null for the other features, whose proposals are seen by everyone.
    /// </summary>
    [MaxLength(100)] public string? RequestedBy { get; set; }
    public int? RequestId { get; set; }
}

/// <summary>OPT-17: monthly counts kept after the purge of the proposals.</summary>
public class ProposalCount
{
    [MaxLength(7)] public string Month { get; set; } = "";   // AAAA-MM
    [MaxLength(40)] public string Feature { get; set; } = "";
    [MaxLength(40)] public string Field { get; set; } = "";
    public int Accepted { get; set; }
    public int Corrected { get; set; }
    public int Rejected { get; set; }
    public int Expired { get; set; }
}

public record CitedRef(string Type, int Id);
/// <param name="RequestId">Draft of assisted drafting: the request it answers (RED-04).</param>
public record ProposalInput(string Feature, string TargetType, int TargetId, string Field, string After, string? Reasons,
    List<CitedRef>? Cited, double? Confidence, int? RequestId = null);
public record CitedView(string Type, int Id, string Reference, string Title);
/// <param name="Stale">Stale: the target has changed since, it can no longer be accepted (OPT-15).</param>
/// <param name="Changed">Draft (never stale) whose record has changed since the request (RED-09).</param>
public record ProposalView(int Id, string Feature, string Field, string? Before, string After, string Reasons, List<CitedView> Cited,
    double? Confidence, DateTime CreatedAt, bool Stale, bool Changed);

/// <summary>
/// Fields a feature can propose, with how they are read and their closed list (OPT-14). A field absent from here is
/// not proposed. The name is the API's (camelCase).
/// </summary>
public static class ProposalFields
{
    /// <param name="Validate">Check of the proposed value, with the targeted record in hand: message (400) or null.</param>
    /// <param name="Other">
    /// The value names a second record of the same type (merge, CMA-05; relationship, CMA-02): its identifier, read from
    /// the value. The proposal then covers the pair; it is decided through its own route, never through the change of
    /// the practice, and several stay open on the same record.
    /// </param>
    /// <param name="Mirror">For a pair without direction (merge): the same proposal seen from the other record.</param>
    /// <param name="MaxLength">Maximum length of the proposed value.</param>
    /// <param name="Draft">
    /// Draft of assisted drafting (RED-09): submitted for a request, seen and decided by its requester alone, never
    /// stale or computed again; several stay open on a record, one per requester.
    /// </param>
    /// <param name="OwnRoute">Accepted through its own route (article created, RED-09), never through the change of the practice.</param>
    /// <param name="Expected">Value of the field that accepting as it is gives, from the current value and the proposed value.</param>
    public record Field(string TargetType, string Name, string Feature, Func<object, string?> Read,
        Func<AppDbContext, object, string, Task<string?>> Validate, Func<string, int?>? Other = null, Func<int, string>? Mirror = null,
        int MaxLength = 2000, bool Draft = false, bool OwnRoute = false, Func<string?, string, string>? Expected = null)
    {
        public bool Pair => Other is not null;
        /// <summary>Decided through its own route: a pair (merge, relationship), or an article draft.</summary>
        public bool DecidedByOwnRoute => Pair || OwnRoute;
    }

    public const string Merge = "merge", Relation = "relation";

    private static int? Id(string v) => int.TryParse(v, out var id) ? id : null;

    private static Func<AppDbContext, object, string, Task<string?>> OneOf(string label, string[] values) =>
        (_, _, v) => Task.FromResult(values.Contains(v) ? null : $"Unknown {label}: “{v}”. Values: {string.Join(", ", values)}.");

    private static Func<AppDbContext, object, string, Task<string?>> Text(string label, int max) =>
        (_, _, v) => Task.FromResult(string.IsNullOrWhiteSpace(v) ? $"Empty {label}." : v.Length > max ? $"{label}: {max} characters at most." : null);

    public static readonly Field[] All =
    [
        // Assisted ticket triage (TRI-03, TRI-04).
        new("incident", "impact", FeatureCatalog.AssistedTriage, e => ((Incident)e).Impact, OneOf("Impact", Priority.Impacts)),
        new("incident", "category", FeatureCatalog.AssistedTriage, e => ((Incident)e).Category,
            async (db, _, v) => (await Category.CheckAsync(db, "incident", v, null)).Error ?? (string.IsNullOrWhiteSpace(v) ? "Empty category." : null)),
        new("incident", "serviceId", FeatureCatalog.AssistedTriage, e => ((Incident)e).ServiceId?.ToString(),
            async (db, _, v) => int.TryParse(v, out var id) && await db.Services.AnyAsync(s => s.Id == id && s.Status == "In service")
                ? null : $"Unknown or retired service: “{v}”."),
        new("incident", "owner", FeatureCatalog.AssistedTriage, e => ((Incident)e) is { OwnerType: "Group" } i ? i.OwnerId : null,
            Text("Assignment group", 200)),
        // Assisted CMDB (CMA-02).
        new("ci", "title", FeatureCatalog.AssistedCmdb, e => ((ConfigurationItem)e).Title, Text("Name", 200)),
        new("ci", "ciType", FeatureCatalog.AssistedCmdb, e => ((ConfigurationItem)e).CiType, OneOf("CI type", ConfigurationItem.Types)),
        new("ci", "criticality", FeatureCatalog.AssistedCmdb, e => ((ConfigurationItem)e).Criticality, OneOf("Criticality", ConfigurationItem.Criticalities)),
        new("ci", "operatingSystem", FeatureCatalog.AssistedCmdb, e => ((ConfigurationItem)e).OperatingSystem, Text("Operating system", 150)),
        new("ci", "vendor", FeatureCatalog.AssistedCmdb, e => ((ConfigurationItem)e).Vendor, Text("Vendor", 100)),
        new("ci", "model", FeatureCatalog.AssistedCmdb, e => ((ConfigurationItem)e).Model, Text("Model", 100)),
        // CMA-05: merge the targeted CI into the other one (its identifier), which the proposal suggests keeping.
        new("ci", Merge, FeatureCatalog.AssistedCmdb, _ => null, CiMerge.ValidateAsync, Id, target => target.ToString()),
        // CMA-02: relate the targeted CI to another one, "<identifier>|<relationship type>"; the direction counts.
        new("ci", Relation, FeatureCatalog.AssistedCmdb, _ => null, CiRelate.ValidateAsync, v => CiRelate.Parse(v)?.Target),
        // CMA-08: staging help, a candidate CI for the asset, or a type for the creation; decided on reconciliation (CFG-40).
        new("asset", "matchedCiId", FeatureCatalog.AssistedCmdb, e => ((DiscoveredAsset)e).MatchedCiId?.ToString(), AssistedStaging.ValidateCandidateAsync),
        new("asset", "ciType", FeatureCatalog.AssistedCmdb, e => ((DiscoveredAsset)e).DetectedType, OneOf("CI type", ConfigurationItem.Types)),
        // Assisted drafting (RED-01, RED-06): an article draft on a resolved incident, accepted by its creation;
        // the review of a major incident in the problem's description, which it fills or completes (RED-09).
        new("incident", "article", FeatureCatalog.AssistedDrafting, _ => null, ArticleDraft.ValidateAsync,
            MaxLength: ArticleDraft.MaxValue, Draft: true, OwnRoute: true),
        new("problem", "description", FeatureCatalog.AssistedDrafting, e => ((Problem)e).Description, Text("Review", ReviewDraft.MaxLength),
            MaxLength: ReviewDraft.MaxLength, Draft: true, Expected: ReviewDraft.Combine),
    ];

    public static Field? Of(string targetType, string name) => All.FirstOrDefault(f => f.TargetType == targetType && f.Name == name);

    public static async Task<object?> LoadAsync(AppDbContext db, string targetType, int id) => targetType switch
    {
        "incident" => await db.Incidents.FindAsync(id),
        "ci" => await db.ConfigurationItems.FindAsync(id),
        "asset" => await db.DiscoveredAssets.FindAsync(id),
        "problem" => await db.Problems.FindAsync(id),
        _ => null
    };

    /// <summary>What a proposal keeps of its target: identifier, perimeter, last change (staleness, OPT-15).</summary>
    public record Stamped(int Id, int PerimeterId, DateTime UpdatedAt);

    /// <summary>A record of a practice, or a staging asset (last seen: its last change).</summary>
    public static Stamped? Stamp(object? target) => target switch
    {
        Records.Record r => new(r.Id, r.PerimeterId, r.UpdatedAt),
        DiscoveredAsset a => new(a.Id, a.PerimeterId, a.LastSeenAt),
        _ => null
    };

    /// <summary>Origin in the audit log when a proposal is applied (OPT-08).</summary>
    public static string OriginOf(string feature) => feature switch
    {
        FeatureCatalog.AssistedTriage => AuditEntry.AssistedTriage,
        FeatureCatalog.AssistedCmdb => AuditEntry.AssistedCmdb,
        FeatureCatalog.AssistedDrafting => AuditEntry.AssistedDrafting,
        _ => AuditEntry.Saisie
    };
}

public static class ProposalDecisions
{
    /// <summary>Header of a change that applies a proposal (OPT-15).</summary>
    public const string Header = "X-S-Aloha-Proposal";

    /// <summary>
    /// TRI-09: header of a creation that carries suggestions applied while typing: JSON encoded for the URL,
    /// <c>[{ "feature", "field", "value" }]</c>, 10 at most.
    /// </summary>
    public const string SuggestionsHeader = "X-S-Aloha-Suggestions";

    public record AppliedSuggestion(string? Feature, string? Field, string? Value);

    /// <summary>Field of the audit log where a change of this field is written (identifiers do not appear there).</summary>
    private static readonly Dictionary<string, string> AuditField = new() { ["serviceId"] = "affectedService", ["owner"] = "ownerDisplayName" };

    /// <summary>
    /// TRI-09, TRI-10, OPT-08: at creation, each suggestion applied while typing and still carried by the record becomes
    /// an accepted proposal (counted in the month) and an audit log line with the origin "Assisted ticket triage". A
    /// feature switched off, a field it does not propose, a value the agent changed afterwards, or an unreadable header:
    /// ignored, without an error.
    /// </summary>
    public static async Task RecordAppliedAsync(AppDbContext db, IFeatureGate gate, string targetType, Records.Record e, string? header,
        string by, string byDisplay)
    {
        if (string.IsNullOrWhiteSpace(header)) return;
        List<AppliedSuggestion> applied;
        try { applied = JsonSerializer.Deserialize<List<AppliedSuggestion>>(Uri.UnescapeDataString(header), JsonSerializerOptions.Web) ?? []; }
        catch (Exception ex) when (ex is JsonException or UriFormatException) { return; }
        var enabled = await gate.EnabledAsync();
        var now = DateTime.UtcNow;
        foreach (var a in applied.Where(a => a.Feature is not null && a.Field is not null && a.Value is not null)
                     .DistinctBy(a => (a.Feature, a.Field)).Take(10))
        {
            var field = ProposalFields.Of(targetType, a.Field!);
            if (field is null || field.Feature != a.Feature || !enabled.Contains(field.Feature)) continue;
            var value = field.Read(e);
            if (!string.Equals(value, a.Value, StringComparison.OrdinalIgnoreCase)) continue;
            var p = new Proposal
            {
                Feature = field.Feature, TargetType = targetType, TargetId = e.Id, PerimeterId = e.PerimeterId, Field = field.Name,
                Before = null, After = value!, Reasons = "Applied while typing", CitedJson = "[]", CreatedAt = now,
                Status = Proposal.Accepted, FinalValue = value, DecidedAt = now, DecidedBy = by,
            };
            db.Proposals.Add(p);
            await CountAsync(db, p, Proposal.Accepted);
            var shown = field.Name switch
            {
                "serviceId" when int.TryParse(value, out var sid) => await db.Services.Where(x => x.Id == sid).Select(x => x.Title).FirstOrDefaultAsync() ?? value,
                _ => value,
            };
            db.AuditEntries.Add(new Audit.AuditEntry
            {
                EntityType = targetType, EntityId = e.Id, Reference = e.Reference, Action = Audit.AuditEntry.Modification,
                Field = AuditField.GetValueOrDefault(field.Name, field.Name), OldValue = null, NewValue = shown,
                Author = by, AuthorDisplayName = byDisplay, At = now, Origin = ProposalFields.OriginOf(field.Feature),
            });
        }
        await db.SaveChangesAsync();
    }

    /// <summary>RED-09: a proposal is seen by everyone who sees its target, except a draft: by its requester alone.</summary>
    public static bool SeenBy(Proposal p, string user) => p.RequestedBy is null || p.RequestedBy == user.ToLowerInvariant();

    /// <summary>OPT-15, OPT-17: decision recorded, and counted in the month.</summary>
    public static async Task DecideAsync(AppDbContext db, Proposal p, string status, string? finalValue, string by)
    {
        (p.Status, p.FinalValue, p.DecidedAt, p.DecidedBy) = (status, finalValue, DateTime.UtcNow, by);
        await CountAsync(db, p, status);
        await db.SaveChangesAsync();
    }

    public static async Task CountAsync(AppDbContext db, Proposal p, string status)
    {
        var month = DateTime.UtcNow.ToString("yyyy-MM");
        var row = await db.ProposalCounts.FindAsync(month, p.Feature, p.Field);
        if (row is null) db.ProposalCounts.Add(row = new ProposalCount { Month = month, Feature = p.Feature, Field = p.Field });
        switch (status)
        {
            case Proposal.Accepted: row.Accepted++; break;
            case Proposal.Corrected: row.Corrected++; break;
            case Proposal.Rejected: row.Rejected++; break;
            case Proposal.Expired: row.Expired++; break;
        }
    }

    public static List<CitedRef> Cited(Proposal p)
    {
        try { return JsonSerializer.Deserialize<List<CitedRef>>(p.CitedJson, JsonSerializerOptions.Web) ?? []; }
        catch (JsonException) { return []; }
    }
}

/// <summary>
/// OPT-17: an open proposal expires at 30 days; a decided proposal is purged at 13 months; the monthly counts stay.
/// Daily pass.
/// </summary>
public class ProposalsRetention(IServiceScopeFactory scopes, ILogger<ProposalsRetention> logger) : BackgroundService
{
    public static readonly TimeSpan OpenFor = TimeSpan.FromDays(30);
    public const int KeepMonths = 13;

    public static async Task<(int Expired, int Purged)> RunAsync(AppDbContext db, DateTime now)
    {
        var stale = await db.Proposals.Where(p => p.Status == Proposal.Open && p.CreatedAt < now - OpenFor).ToListAsync();
        foreach (var p in stale)
        {
            (p.Status, p.DecidedAt, p.DecidedBy) = (Proposal.Expired, now, "Operating system");
            await ProposalDecisions.CountAsync(db, p, Proposal.Expired);
            await db.SaveChangesAsync();
        }
        var limit = now.AddMonths(-KeepMonths);
        var purged = await db.Proposals.Where(p => p.Status != Proposal.Open && p.DecidedAt < limit).ExecuteDeleteAsync();
        // TRI-14: a closed probable outage is kept like a decided proposal, 13 months; its members go with it.
        purged += await db.ProbableOutages.Where(o => o.ClosedAt != null && o.ClosedAt < limit).ExecuteDeleteAsync();
        return (stale.Count, purged);
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var (expired, purged) = await RunAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>(), DateTime.UtcNow);
                if (expired + purged > 0) logger.LogInformation("Proposals: {Expired} expired, {Purged} purged.", expired, purged);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Proposals: retention pass failed.");
            }
            await Task.Delay(TimeSpan.FromDays(1), ct);
        }
    }
}
