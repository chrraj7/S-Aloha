using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Features;

namespace SAloha.Api.Modules.IncidentManagement;

/// <summary>
/// Measurement of assisted triage per field (TRI-10), shared by Administration › Optional features (the whole
/// installation, 30 and 90 days) and by the managers' reporting (period and managed perimeters, TRI-15).
/// </summary>
public static class TriageMeasure
{
    /// <summary>A suggestion: its field, its status, the targeted incident, its date.</summary>
    public record Row(string Field, string Status, int TargetId, DateTime CreatedAt);

    /// <summary>Measured fields, in the order of the page, and their label.</summary>
    public static readonly (string Field, string Label)[] Measured =
        [("category", "Category"), ("serviceId", "Service"), ("owner", "Assignment group"), ("impact", "Impact")];

    /// <summary>Incidents targeted by an open suggestion and still "New": their suggestions are waiting.</summary>
    public static async Task<HashSet<int>> StillNewAsync(AppDbContext db, IEnumerable<Row> rows)
    {
        var open = rows.Where(r => r.Status == Proposal.Open).Select(r => r.TargetId).Distinct().ToList();
        return (await db.Incidents.AsNoTracking().Where(i => open.Contains(i.Id) && i.Status == "New").Select(i => i.Id).ToListAsync()).ToHashSet();
    }

    private static int Share(int n, int total) => total == 0 ? 0 : (int)Math.Round(n * 100.0 / total);

    /// <summary>Per field: decided (accepted, corrected, rejected, left), their shares, and those waiting.</summary>
    public static List<object> Fields(IEnumerable<Row> rows, ISet<int> stillNew)
    {
        var list = rows.ToList();
        return Measured.Select(m =>
        {
            var mine = list.Where(r => r.Field == m.Field).ToList();
            int accepted = mine.Count(r => r.Status == Proposal.Accepted), corrected = mine.Count(r => r.Status == Proposal.Corrected),
                rejected = mine.Count(r => r.Status == Proposal.Rejected),
                left = mine.Count(r => r.Status == Proposal.Expired || (r.Status == Proposal.Open && !stillNew.Contains(r.TargetId))),
                pending = mine.Count(r => r.Status == Proposal.Open && stillNew.Contains(r.TargetId));
            var decided = accepted + corrected + rejected + left;
            return (object)new
            {
                m.Field, m.Label, Decided = decided, Accepted = accepted, Corrected = corrected, Rejected = rejected, Left = left, Pending = pending,
                AcceptedShare = Share(accepted, decided), CorrectedShare = Share(corrected, decided),
                RejectedShare = Share(rejected, decided), LeftShare = Share(left, decided),
            };
        }).ToList();
    }
}
