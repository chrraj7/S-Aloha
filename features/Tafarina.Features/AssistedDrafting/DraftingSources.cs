using System.Globalization;
using System.Text;
using Tafarina.Features.Host;
using Tafarina.Features.LanguageModel;

namespace Tafarina.Features.AssistedDrafting;

/// <summary>
/// Les sources d'un brouillon, lues avec les droits du demandeur (RED-03) : leur texte envoyé au modèle (avant
/// pseudonymisation, la base du contrôle des faits, RED-07), les fiches citables (références → enregistrements cités) et
/// ce qu'il faut signaler à la relecture (notes de travail, RED-08).
/// </summary>
public sealed record DraftSources(string Text, IReadOnlyDictionary<string, CitedRef> Records, bool WorkNotes, int MajorIncidents = 0);

/// <summary>
/// RED-05 : ce qui part au modèle, en fonctions pures. Article : titre, description, résolution et son code, catégorie,
/// service, les derniers commentaires (publics et notes de travail), bornés chacun et en tout. Revue : pour chaque incident
/// majeur relié et visible, titre, description, impact, service, résolution, chronologie tirée du journal d'audit (dates
/// <c>JJ/MM/AAAA HH:mm</c> dans le fuseau de l'organisation, nommé), incidents enfants (nombre et services), commentaires.
/// Ni pièce jointe ni secret ; les comptes et les noms des personnes se déclarent au pseudonymiseur (OPT-24).
/// </summary>
public static class DraftingSources
{
    /// <summary>Longueur gardée d'un champ libre (description, résolution).</summary>
    public const int FieldMax = 4000;
    /// <summary>Incidents majeurs, et enfants par incident, au plus dans une revue.</summary>
    public const int MaxMajors = 10, MaxChildrenRead = 20;
    /// <summary>Champ du journal d'audit d'un enfant qui trace son rattachement (INC-16) : références de l'ancien et du nouveau parent.</summary>
    public const string ParentField = "incident parent";

    public static string Cut(string? text, int max)
    {
        var t = (text ?? "").Trim();
        return t.Length <= max ? t : t[..max].TrimEnd() + " […]";
    }

    /// <summary>Fuseau de l'organisation ; inconnu du conteneur : UTC, nommé tel.</summary>
    public static TimeZoneInfo Zone(string? id)
    {
        if (!string.IsNullOrWhiteSpace(id))
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException) { }
        return TimeZoneInfo.Utc;
    }

    public static string ZoneName(TimeZoneInfo zone) => zone == TimeZoneInfo.Utc ? "UTC" : zone.Id;

    /// <summary>RED-06 : le format imposé des dates et heures, que le contrôle des faits compare.</summary>
    public static string Stamp(DateTime utc, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);

    /// <summary>Les personnes nommées par une fiche, déclarées au pseudonymiseur comme des comptes (jamais rétablies dans un article).</summary>
    public static void DeclarePeople(Pseudonymizer pseudo, DraftIncident i)
    {
        foreach (var v in new[] { i.OwnerId, i.OwnerDisplayName, i.CallerId, i.CallerDisplayName, i.CreatedBy, i.CreatedByDisplayName })
            pseudo.Declare(Pseudonymizer.Account, v);
    }

    /// <summary>RED-05 : les derniers commentaires, du plus ancien au plus récent, bornés chacun et en tout ; les notes de travail marquées.</summary>
    public static (string Text, bool WorkNotes) Comments(IReadOnlyList<DraftComment> comments, DraftingLimits limits, Pseudonymizer pseudo)
    {
        var kept = new List<string>();
        var total = 0;
        var notes = false;
        foreach (var c in comments.OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id).Take(limits.Comments))
        {
            var body = Cut(c.Body, limits.CommentChars);
            if (total + body.Length > limits.CommentsChars) break;
            total += body.Length;
            pseudo.Declare(Pseudonymizer.Account, c.Author).Declare(Pseudonymizer.Account, c.AuthorDisplayName);
            var note = c.Visibility == "Note";
            notes |= note;
            kept.Add($"- {(note ? "[note de travail] " : "")}{body.Replace("\n", "\n  ")}");
        }
        kept.Reverse();
        return (kept.Count == 0 ? "(aucun)" : string.Join("\n", kept), notes);
    }

    /// <summary>RED-05, tâche Article : l'incident résolu et ses derniers commentaires.</summary>
    public static DraftSources Article(DraftIncident i, IReadOnlyList<DraftComment> comments, DraftingLimits limits, Pseudonymizer pseudo)
    {
        DeclarePeople(pseudo, i);
        var (text, notes) = Comments(comments, limits, pseudo);
        var b = new StringBuilder();
        b.AppendLine($"Incident {i.Reference} ({i.Status})");
        b.AppendLine($"Titre : {i.Title}");
        b.AppendLine($"Service : {Or(i.AffectedService)}");
        b.AppendLine($"Catégorie : {Or(i.Category)}");
        b.AppendLine("Description :").AppendLine(Or(Cut(i.Description, FieldMax)));
        b.AppendLine($"Résolution ({Or(i.ResolutionCode)}) :").AppendLine(Or(Cut(i.Resolution, FieldMax)));
        b.AppendLine("Commentaires, du plus ancien au plus récent :").Append(text);
        return new DraftSources(b.ToString(), new Dictionary<string, CitedRef> { [i.Reference ?? ""] = new("incident", i.Id) }, notes);
    }

    /// <summary>Un incident majeur de la revue, lu avec ses sources.</summary>
    public sealed record Major(DraftIncident Incident, IReadOnlyList<DraftHistoryEntry> History, IReadOnlyList<DraftIncident> Children,
        IReadOnlyDictionary<int, DateTime> AttachedAt, IReadOnlyList<DraftComment> Comments);

    /// <summary>
    /// RED-05 : la chronologie d'un incident majeur, tirée de son journal d'audit — création, déclaration majeure,
    /// changements de responsable et de statut, résolution — et du rattachement de ses enfants visibles.
    /// </summary>
    public static List<(DateTime At, string Line)> Chronology(Major m)
    {
        var lines = new List<(DateTime, string)>();
        foreach (var h in m.History)
        {
            var line = (h.Action, h.Field) switch
            {
                ("Création", _) => $"création de {m.Incident.Reference}" + (h.NewValue is { Length: > 0 } s ? $" (statut {s})" : ""),
                ("Transition" or "Transition forcée", "status") => $"statut {h.OldValue} → {h.NewValue}",
                ("Modification", "isMajor") when h.NewValue is "True" or "true" => "déclaré incident majeur",
                ("Modification", "isMajor") => "n'est plus un incident majeur",
                ("Modification", "ownerDisplayName") => $"responsable : {Or(h.NewValue)}",
                ("Modification", "resolution") when !string.IsNullOrWhiteSpace(h.NewValue) => "résolution renseignée",
                _ => null,
            };
            if (line is not null) lines.Add((h.At, line));
        }
        foreach (var c in m.Children)
            if (m.AttachedAt.TryGetValue(c.Id, out var at))
                lines.Add((at, $"rattachement de {c.Reference} ({Or(c.AffectedService)})"));
        return lines.OrderBy(l => l.Item1).ToList();
    }

    /// <summary>RED-05, tâche Revue : le problème et ses incidents majeurs visibles.</summary>
    public static DraftSources Review(DraftProblem problem, IReadOnlyList<Major> majors, DraftingLimits limits, TimeZoneInfo zone, Pseudonymizer pseudo)
    {
        var records = new Dictionary<string, CitedRef> { [problem.Reference ?? ""] = new("problem", problem.Id) };
        var notes = false;
        var b = new StringBuilder();
        b.AppendLine($"Problème {problem.Reference} : {problem.Title}");
        b.AppendLine($"Dates et heures dans le fuseau {ZoneName(zone)}, au format JJ/MM/AAAA HH:mm.");
        foreach (var m in majors)
        {
            var i = m.Incident;
            DeclarePeople(pseudo, i);
            records[i.Reference ?? ""] = new("incident", i.Id);
            b.AppendLine().AppendLine($"Incident majeur {i.Reference} : {i.Title}");
            b.AppendLine($"Impact : {Or(i.Impact)} · Service : {Or(i.AffectedService)} · Statut : {i.Status}");
            b.AppendLine("Description :").AppendLine(Or(Cut(i.Description, FieldMax)));
            b.AppendLine($"Résolution ({Or(i.ResolutionCode)}) :").AppendLine(Or(Cut(i.Resolution, FieldMax)));
            b.AppendLine("Chronologie :");
            foreach (var (at, line) in Chronology(m)) b.AppendLine($"- {Stamp(at, zone)} — {line}");
            var services = m.Children.Select(c => Or(c.AffectedService)).Distinct().Order().ToList();
            b.AppendLine($"Incidents enfants : {m.Children.Count}" + (services.Count > 0 ? $" ({string.Join(", ", services)})" : ""));
            foreach (var c in m.Children) records[c.Reference ?? ""] = new("incident", c.Id);
            var (text, workNotes) = Comments(m.Comments, limits, pseudo);
            notes |= workNotes;
            b.AppendLine("Commentaires, du plus ancien au plus récent :").AppendLine(text);
        }
        return new DraftSources(b.ToString().TrimEnd(), records, notes, majors.Count);
    }

    /// <summary>
    /// SCM-50, SCM-51 : les sources d'un brouillon sur un exercice. L'API en a dressé le texte ; les personnes qu'il nomme
    /// partent sous un jeton de compte, les composants sous un jeton d'hôte (OPT-24), rétablis dans le brouillon : il sera
    /// lu de ceux qui voient l'exercice, comme ses sources.
    /// </summary>
    public static DraftSources Exercise(ExerciseDraftData data, Pseudonymizer pseudo)
    {
        foreach (var person in data.People ?? []) pseudo.Declare(Pseudonymizer.Account, person);
        foreach (var host in data.Hosts ?? []) pseudo.Declare(Pseudonymizer.Host, host);
        var records = new Dictionary<string, CitedRef>();
        foreach (var r in data.Records ?? []) records[r.Reference] = new(r.Type, r.Id);
        return new DraftSources((data.Text ?? "").Trim(), records, false);
    }

    private static string Or(string? v) => string.IsNullOrWhiteSpace(v) ? "—" : v.Trim();
}
