using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Modules.ServiceConfigurationManagement;

namespace Tafarina.Api.Modules.ServiceContinuityManagement;

/// <summary>
/// Dernière épreuve d'un service (SCM-34) : sa dernière Reprise réalisée à un format mesuré. Elle fait foi : complète,
/// dans le RTO et le RPO cibles et de moins de 12 mois, elle donne le niveau 5 ; hors cible, elle le retire.
/// </summary>
public record LastProof(int ExerciseId, string Reference, int PerimeterId, string Format, DateTime PerformedOn, decimal? RecoveryHours,
    decimal? DataLossHours, bool Complete, bool NotRecovered, IReadOnlyList<string> Gaps)
{
    /// <summary>L'instant à partir duquel un événement est « depuis l'épreuve » : la fin de l'opération ; sans conduite, le début du jour de réalisation.</summary>
    public DateTime Since { get; init; } = PerformedOn;
}

/// <summary>SCM-37 : ce qui est survenu depuis l'épreuve et demande de confirmer la preuve — un changement, un incident majeur.</summary>
public record ProofCause(string Type, int Id, string Reference, string Title, DateTime At);

/// <summary>SCM-37 : « preuve maintenue », attestée par un gestionnaire du périmètre du service, avec son motif.</summary>
public class ProofConfirmation
{
    public int Id { get; set; }
    public int ServiceId { get; set; }
    public DateTime ConfirmedAt { get; set; }
    [MaxLength(100)] public string ConfirmedBy { get; set; } = "";
    [MaxLength(200)] public string ConfirmedByDisplayName { get; set; } = "";
    [MaxLength(500)] public string Reason { get; set; } = "";
}

public record ProofConfirmationDto(string? Reason);

public static class ExerciseProofs
{
    private static readonly string[] Done = ["Réalisé", "Clos"];

    /// <summary>La dernière épreuve de chaque service donné : par date de réalisation, puis par fin d'opération et par exercice.</summary>
    public static async Task<Dictionary<int, LastProof>> LastAsync(AppDbContext db, IReadOnlyCollection<int> serviceIds)
    {
        var zone = await Core.Organisation.OrganisationClock.ZoneAsync(db);
        var exercises = await db.ContinuityExercises.AsNoTracking().Include(e => e.Services).ThenInclude(s => s.Service)
            .Where(e => e.Type == "Reprise" && e.Format != "Sur table" && Done.Contains(e.Status) && e.PerformedOn != null
                        && e.Services.Any(s => serviceIds.Contains(s.ServiceId))).AsSplitQuery().ToListAsync();
        return exercises.SelectMany(e => e.Services.Where(s => serviceIds.Contains(s.ServiceId)).Select(s => (Exercise: e, Aimed: s)))
            .GroupBy(x => x.Aimed.ServiceId)
            .ToDictionary(g => g.Key, g =>
            {
                var (e, s) = g.OrderByDescending(x => x.Exercise.PerformedOn).ThenByDescending(x => x.Exercise.EndedAt ?? DateTime.MinValue)
                    .ThenByDescending(x => x.Exercise.Id).First();
                return new LastProof(e.Id, e.Reference, e.PerimeterId, e.Format, e.PerformedOn!.Value, s.RecoveryHours, s.DataLossHours,
                    s.RecoveryHours is not null && !s.Partial && !s.NotRecovered, s.NotRecovered, ExerciseMeasures.Gaps(s))
                {
                    // Sans conduite : le début du jour de réalisation, à l'heure de l'organisation (ORG-12).
                    Since = e.EndedAt ?? Core.Organisation.OrganisationClock.StartOfDayIn(zone, e.PerformedOn!.Value),
                };
            });
    }

    /// <summary>
    /// SCM-37 : pour chaque service éprouvé, ce qui est survenu depuis son épreuve, ou depuis la dernière attestation « preuve
    /// maintenue » : un changement Normal ou Urgent mis en œuvre sur un CI de sa carte, un incident majeur qui l'a touché.
    /// </summary>
    public static async Task<Dictionary<int, List<ProofCause>>> CausesAsync(AppDbContext db, IReadOnlyDictionary<int, LastProof> proofs)
    {
        var causes = proofs.Keys.ToDictionary(id => id, _ => new List<ProofCause>());
        if (proofs.Count == 0) return causes;
        var ids = proofs.Keys.ToList();
        var confirmed = (await db.ProofConfirmations.AsNoTracking().Where(c => ids.Contains(c.ServiceId))
                .GroupBy(c => c.ServiceId).Select(g => new { ServiceId = g.Key, At = g.Max(c => c.ConfirmedAt) }).ToListAsync())
            .ToDictionary(c => c.ServiceId, c => c.At);
        // Depuis l'épreuve, ou depuis l'attestation, plus récente.
        DateTime Since(int serviceId) => new[] { proofs[serviceId].Since, confirmed.GetValueOrDefault(serviceId) }.Max();
        var oldest = ids.Min(Since);

        var cisOf = (await Resilience.ExecutionPlanAsync(db, ids)).SelectMany(i => i.ServiceIds.Select(s => (Service: s, Ci: i.CiId))).ToLookup(x => x.Service, x => x.Ci);
        var changes = await db.Changes.AsNoTracking().Where(c => (c.ChangeType == "Normal" || c.ChangeType == "Urgent") && c.ImplementedAt != null && c.ImplementedAt > oldest)
            .Select(c => new { c.Id, c.Reference, c.Title, At = c.ImplementedAt!.Value }).ToListAsync();
        var changeIds = changes.Select(c => c.Id).ToList();
        var touched = (await db.ItemLinks.AsNoTracking().Where(l => (l.FromType == "change" && changeIds.Contains(l.FromId) && l.ToType == "ci")
                                                                  || (l.ToType == "change" && changeIds.Contains(l.ToId) && l.FromType == "ci"))
                .Select(l => new { Change = l.FromType == "change" ? l.FromId : l.ToId, Ci = l.FromType == "change" ? l.ToId : l.FromId }).ToListAsync())
            .ToLookup(l => l.Change, l => l.Ci);
        var incidents = await db.Incidents.AsNoTracking().Where(i => i.IsMajor && i.ServiceId != null && ids.Contains(i.ServiceId.Value) && i.CreatedAt > oldest)
            .Select(i => new { i.Id, i.Reference, i.Title, i.CreatedAt, ServiceId = i.ServiceId!.Value }).ToListAsync();

        foreach (var id in ids)
        {
            var since = Since(id);
            var map = cisOf[id].ToHashSet();
            causes[id].AddRange(changes.Where(c => c.At > since && touched[c.Id].Any(map.Contains)).Select(c => new ProofCause("change", c.Id, c.Reference, c.Title, c.At)));
            causes[id].AddRange(incidents.Where(i => i.ServiceId == id && i.CreatedAt > since).Select(i => new ProofCause("incident", i.Id, i.Reference, i.Title, i.CreatedAt)));
            causes[id].Sort((a, b) => a.At.CompareTo(b.At));
        }
        return causes;
    }
}
