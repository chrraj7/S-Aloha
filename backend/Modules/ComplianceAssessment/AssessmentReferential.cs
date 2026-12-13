using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;

namespace SAloha.Api.Modules.ComplianceAssessment;

/// <summary>Requirement as an assessment assessed it (NIS-18), level included (NIS-27; absent from assessments frozen before).</summary>
public record EvaluatedRequirement(int Id, string Code, int ObjectiveId, string ObjectiveTitle, string Pillar, string Theme, int Order,
    int? Level = null);

/// <summary>
/// NIS-18: an assessment is attached to the version of the framework it assessed. On
/// validation, the list of applicable requirements (code, objective, pillar, theme) is
/// frozen: a new built-in structure — requirement added, applicability or objective
/// changed — changes neither the score nor the questionnaire of a validated assessment.
/// Reopening it realigns it with the framework in force, built in or imported (NIS-26).
/// </summary>
public static class AssessmentReferential
{
    /// <summary>Applicable requirements according to the framework in force (built in or imported, NIS-26), retired requirements excluded.</summary>
    public static async Task<List<EvaluatedRequirement>> CurrentAsync(AppDbContext db, Assessment e) =>
        (await db.SecurityRequirements.AsNoTracking().Include(r => r.Objective).Where(r => !r.Retired).ToListAsync())
            .Where(e.Applies).OrderBy(r => r.Order)
            .Select(r => new EvaluatedRequirement(r.Id, r.Code, r.ObjectiveId, r.Objective!.Title, r.Objective.Pillar, r.Theme, r.Order, r.Level))
            .ToList();

    /// <summary>Requirements of the assessment: frozen if it is validated, otherwise those of the framework in force.</summary>
    public static async Task<List<EvaluatedRequirement>> RequirementsAsync(AppDbContext db, Assessment e) =>
        e.FrozenRequirementsJson is { } json
            ? JsonSerializer.Deserialize<List<EvaluatedRequirement>>(json) ?? []
            : await CurrentAsync(db, e);

    /// <summary>Freezes the requirements and the version on validation; releases them on reopening.</summary>
    public static async Task AlignAsync(AppDbContext db, Assessment e)
    {
        if (e.Status == "Validated")
        {
            e.FrozenRequirementsJson ??= JsonSerializer.Serialize(await CurrentAsync(db, e));
            return;
        }
        e.FrozenRequirementsJson = null;
        e.ReferentialVersion = await ReferentialStore.CurrentVersionAsync(db);
    }

    /// <summary>
    /// At start-up, BEFORE the alignment of the built-in structure: freezes the validated
    /// assessments that are not frozen yet (earlier than NIS-18), on the structure they
    /// assessed.
    /// </summary>
    public static void FreezeValidated(AppDbContext db)
    {
        if (!db.SecurityRequirements.Any()) return;
        var pending = db.Assessments.Where(a => a.Status == "Validated" && a.FrozenRequirementsJson == null).ToList();
        foreach (var a in pending) AlignAsync(db, a).GetAwaiter().GetResult();
        if (pending.Count > 0) db.SaveChanges();
    }
}
