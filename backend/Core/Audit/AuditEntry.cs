using System.ComponentModel.DataAnnotations;

namespace SAloha.Api.Core.Audit;

/// <summary>
/// Line of the audit log (SOC-20): who did what, when, on which record. The record is named as in
/// links (type and identifier); its reference is copied to stay readable after deletion.
/// </summary>
public class AuditEntry
{
    public const string Creation = "Creation";
    public const string Modification = "Modification";
    public const string Transition = "Transition";
    public const string ForcedTransition = "Forced transition";
    public const string Deletion = "Deletion";
    public const string LinkAdded = "Link added";
    public const string LinkRemoved = "Link removed";

    /// <summary>OPT-08: origin of a change; "Manual" except when it applies a proposal.</summary>
    public const string Saisie = "Manual", AssistedTriage = "Assisted ticket triage", AssistedCmdb = "Assisted CMDB",
        AssistedDrafting = "Assisted drafting";
    public static readonly string[] Origins = [Saisie, AssistedTriage, AssistedCmdb, AssistedDrafting];

    public long Id { get; set; }
    [MaxLength(20)] public string EntityType { get; set; } = "";
    public int EntityId { get; set; }
    [MaxLength(20)] public string Reference { get; set; } = "";
    [MaxLength(30)] public string Action { get; set; } = "";
    /// <summary>Field changed (property name in camelCase, as in the API), or element concerned.</summary>
    [MaxLength(100)] public string? Field { get; set; }
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    /// <summary>Reason entered (forced transition, later reopening, rejection…).</summary>
    public string? Reason { get; set; }
    [MaxLength(100)] public string Author { get; set; } = "";
    [MaxLength(200)] public string AuthorDisplayName { get; set; } = "";
    public DateTime At { get; set; } = DateTime.UtcNow;
    [MaxLength(30)] public string Origin { get; set; } = Saisie;
}

/// <summary>
/// OPT-08: origin of the log lines written during a <c>using (AuditOrigin.Use(…))</c> block, for
/// instance applying a proposal of an optional feature. Asynchronous scope: it follows the
/// <c>await</c>s of the block, and leaks neither to another request nor to a background task.
/// </summary>
public static class AuditOrigin
{
    private static readonly AsyncLocal<string?> current = new();
    public static string Current => current.Value ?? AuditEntry.Saisie;

    public static IDisposable Use(string origin)
    {
        if (!AuditEntry.Origins.Contains(origin)) throw new ArgumentException($"Unknown origin: {origin}", nameof(origin));
        var previous = current.Value;
        current.Value = origin;
        return new Restore(() => current.Value = previous);
    }

    private sealed class Restore(Action restore) : IDisposable { public void Dispose() => restore(); }
}
