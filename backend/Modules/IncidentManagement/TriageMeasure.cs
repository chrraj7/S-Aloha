using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Features;

namespace Tafarina.Api.Modules.IncidentManagement;

/// <summary>
/// Mesure du tri assisté par champ (TRI-10), partagée par Administration › Fonctionnalités optionnelles (toute
/// l'installation, 30 et 90 jours) et par le reporting des gestionnaires (période et périmètres gérés, TRI-15).
/// </summary>
public static class TriageMeasure
{
    /// <summary>Une suggestion : son champ, son statut, l'incident visé, sa date.</summary>
    public record Row(string Field, string Status, int TargetId, DateTime CreatedAt);

    /// <summary>Champs mesurés, dans l'ordre de la page, et leur libellé.</summary>
    public static readonly (string Field, string Label)[] Measured =
        [("category", "Catégorie"), ("serviceId", "Service"), ("owner", "Groupe responsable"), ("impact", "Impact")];

    /// <summary>Incidents visés par une suggestion ouverte et encore « Nouveau » : leurs suggestions attendent.</summary>
    public static async Task<HashSet<int>> StillNewAsync(AppDbContext db, IEnumerable<Row> rows)
    {
        var open = rows.Where(r => r.Status == Proposal.Open).Select(r => r.TargetId).Distinct().ToList();
        return (await db.Incidents.AsNoTracking().Where(i => open.Contains(i.Id) && i.Status == "Nouveau").Select(i => i.Id).ToListAsync()).ToHashSet();
    }

    private static int Share(int n, int total) => total == 0 ? 0 : (int)Math.Round(n * 100.0 / total);

    /// <summary>Par champ : décidées (acceptées, corrigées, rejetées, laissées), leurs parts, et celles en attente.</summary>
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
