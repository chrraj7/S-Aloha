using SAloha.Api.Core.Itil;
using System.ComponentModel.DataAnnotations;
using SAloha.Api.Core.Records;

namespace SAloha.Api.Modules.ProblemManagement;

/// <summary>
/// Problem (ITIL, problem management): cause of one or more incidents.
/// Record of the common base (reference, status, owner = problem manager,
/// perimeter), with its root cause analyses and its corrective actions.
/// </summary>
public class Problem : Record, IServiceBound
{
    public static readonly string[] Statuses = ["New", "Under analysis", "Known error", "Resolved", "Closed"];
    /// <summary>
    /// Allowed transitions (SOC-05, PRB-10); empty list: final status. The move
    /// New → Under analysis is also automatic on the first analysis.
    /// </summary>
    public static readonly Dictionary<string, string[]> Transitions = new()
    {
        ["New"] = ["Under analysis", "Closed"],
        ["Under analysis"] = ["Known error", "Resolved"],
        ["Known error"] = ["Resolved", "Closed"],
        ["Resolved"] = ["Closed", "Under analysis"],
        ["Closed"] = ["Under analysis"],
    };

    [MaxLength(10)] public string Impact { get; set; } = "Medium";   // Low, Medium, High
    [MaxLength(10)] public string Urgency { get; set; } = "Medium";// Faible, Moyenne, Élevée
    [MaxLength(10)] public string Priority { get; set; } = "P3";    // P1..P4 (derived from impact x urgency)
    [MaxLength(100)] public string Category { get; set; } = "";     // Network, Server, Application...
    [MaxLength(150)] public string AffectedService { get; set; } = "";
    public int? ServiceId { get; set; }                             // SLM-10: service of the catalogue
    public string? KnownErrorWorkaround { get; set; }               // workaround (Known Error)
    public string? RootCause { get; set; }                          // validated root cause
    /// <summary>PRB-20: Reactive (from incidents, default) or Proactive (trend, risk analysis).</summary>
    [MaxLength(10)] public string Source { get; set; } = "Reactive";
    public static readonly string[] Sources = ["Reactive", "Proactive"];
    [MaxLength(30)] public string? ClosureCode { get; set; }        // closure code (PRB-13)
    public DateTime? ResolvedAt { get; set; }                       // entry into Resolved (PRB-14)
    public string? ReopenReason { get; set; }                       // reason for the last reopening (PRB-10)
    public DateTime? ClosedAt { get; set; }
    public List<RcaAnalysis> Analyses { get; set; } = new();
    public List<CorrectiveAction> Actions { get; set; } = new();
}

public class RcaAnalysis
{
    public int Id { get; set; }
    public int ProblemId { get; set; }
    public Problem? Problem { get; set; }
    [MaxLength(20)] public string Method { get; set; } = "FIVE_WHYS"; // FIVE_WHYS, ISHIKAWA, FTA
    public string DataJson { get; set; } = "{}";                      // structure specific to the method
    public string? Conclusion { get; set; }
    /// <summary>PRB-07: conclusion validated as the root cause of the problem.</summary>
    public DateTime? ValidatedAt { get; set; }
    [MaxLength(200)] public string? ValidatedBy { get; set; }
    [MaxLength(100)] public string CreatedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class CorrectiveAction
{
    public int Id { get; set; }
    public int ProblemId { get; set; }
    public Problem? Problem { get; set; }
    [MaxLength(200)] public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    [MaxLength(20)] public string Status { get; set; } = "To do";  // To do, In progress, Done, Cancelled
    public DateTime? DueDate { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? ApprovalRequestedAt { get; set; }              // approval asked of the A (PRB-25)
    [MaxLength(200)] public string? ApprovalRequestedBy { get; set; }
    public int? ChangeId { get; set; }                              // change that implements the fix (PRB-27)
    [MaxLength(30)] public string? ChangeReference { get; set; }
    [MaxLength(100)] public string CreatedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<RaciAssignment> Raci { get; set; } = new();
}

public class RaciAssignment
{
    public int Id { get; set; }
    public int CorrectiveActionId { get; set; }
    public CorrectiveAction? Action { get; set; }
    [MaxLength(1)] public string Role { get; set; } = "R";           // R, A, C, I
    [MaxLength(10)] public string AssigneeType { get; set; } = "User"; // User | Group
    [MaxLength(200)] public string AssigneeId { get; set; } = "";    // sAMAccountName or name of the AD group
    [MaxLength(250)] public string AssigneeDisplayName { get; set; } = "";
}
