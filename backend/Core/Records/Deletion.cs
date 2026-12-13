using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;

namespace SAloha.Api.Core.Records;

/// <summary>
/// SOC-14: what a deletion takes with it, read from the EF model (dependants deleted in cascade) rather than kept by
/// hand per practice; links, comments and alerts, without a foreign key, are counted separately by the base.
/// </summary>
public static class Deletion
{
    /// <summary>Label of a type of dependant, in the plural.</summary>
    private static readonly Dictionary<string, string> Labels = new()
    {
        ["RcaAnalysis"] = "root-cause analyses", ["CorrectiveAction"] = "corrective actions",
        ["CiRelationship"] = "relationships between CIs", ["ServiceLevelAgreement"] = "agreements (SLA)",
        ["AgreementReview"] = "SLA reviews", ["AssessmentResponse"] = "questionnaire answers",
        ["AssessmentEvidence"] = "evidence", ["ChangeApproval"] = "CAB decisions",
        ["ProjectPhase"] = "phases and steps", ["Milestone"] = "milestones", ["Deliverable"] = "deliverables",
        ["Sprint"] = "sprints", ["WorkItem"] = "backlog items", ["ProjectRisk"] = "risks",
        ["ProjectIssue"] = "project issues",
    };

    public record Impact(string Label, int Count);

    /// <summary>Dependants deleted in cascade with the record <paramref name="id"/> of type <typeparamref name="T"/>.</summary>
    public static async Task<List<Impact>> CascadeAsync<T>(AppDbContext db, int id) where T : class
    {
        var counts = new Dictionary<string, int>();
        var entity = db.Model.FindEntityType(typeof(T))!;
        foreach (var fk in entity.GetReferencingForeignKeys().Where(f => f.DeleteBehavior == DeleteBehavior.Cascade))
        {
            var dependent = fk.DeclaringEntityType.ClrType;
            var property = fk.Properties.Single().Name;
            var n = await (Task<int>)CountMethod.MakeGenericMethod(dependent).Invoke(null, [db, property, id])!;
            if (n == 0) continue;
            var label = Labels.GetValueOrDefault(dependent.Name, dependent.Name);
            counts[label] = counts.GetValueOrDefault(label) + n;
        }
        return counts.Select(c => new Impact(c.Key, c.Value)).ToList();
    }

    private static readonly System.Reflection.MethodInfo CountMethod =
        typeof(Deletion).GetMethod(nameof(CountAsync), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;

    private static Task<int> CountAsync<TDependent>(AppDbContext db, string property, int id) where TDependent : class =>
        db.Set<TDependent>().CountAsync(x => EF.Property<int>(x, property) == id);
}
