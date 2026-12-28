using Tafarina.Features.Host;
using Tafarina.Features.LanguageModel;

namespace Tafarina.Features.AssistedDrafting;

/// <summary>
/// Rédaction assistée (clé <c>assisted-drafting</c>, docs/reference/redaction-assistee.md, ADR-0030). Une demande faite par
/// un utilisateur arrive par le fil (<c>drafting.requested</c>, RED-02) ; le conteneur la prend (En cours), lit ses sources
/// avec les droits du demandeur (RED-03, RED-05), appelle le modèle en priorité sur les analyses de fond (RED-04), contrôle
/// la sortie — schéma et forme (RED-06), faits (RED-07) — puis dépose le brouillon entier avec sa demande (OPT-14), qui la
/// termine, et rend ses comptes. Les trois tâches de la continuité des services (SCM-50) suivent le même chemin, sur des
/// sources que l'API dresse. Un modèle en panne, deux réponses écartées, une source illisible : la demande passe En
/// échec, avec son motif. Rien n'est produit d'office ni recalculé (RED-09).
/// </summary>
public class AssistedDrafting(ApiClient api, LanguageModelClient model, ILogger<AssistedDrafting> log) : IContainerFeature, IEventHandler
{
    public const string FeatureKey = "assisted-drafting";

    public string Key => FeatureKey;
    public string Feature => FeatureKey;
    public IReadOnlyCollection<string> Types { get; } = ["drafting.requested"];

    /// <summary>Une demande qui ne peut aboutir : son motif, rendu à l'API.</summary>
    private sealed class Refused(string reason) : Exception(reason);

    public async Task HandleAsync(FeatureEvent e, CancellationToken ct)
    {
        if (e.EntityType != "drafting-request") return;
        var request = await api.DraftingRequestAsync(e.EntityId, ct);
        // Rejouée après un redémarrage, ou déjà prise : une demande qui n'est plus Demandée ne se refait pas.
        if (request is null || request.Status != "Demandée") return;
        if (!await api.ReportDraftingAsync(request.Id, new DraftingReport("En cours"), ct)) return;
        int schema = 0, facts = 0;
        try
        {
            // RED-13 : une tâche que l'Admin a retirée depuis la demande n'est pas traitée.
            if ((await api.DraftingSettingsAsync(ct))?.Tasks is { } offered && !offered.Contains(request.Task))
                throw new Refused("Tâche retirée par l'administrateur depuis la demande.");
            var limits = request.Limits ?? new DraftingLimits();
            var pseudo = new Pseudonymizer();
            var sources = request.Task switch
            {
                DraftingTasks.Article => await ArticleSourcesAsync(request, limits, pseudo, ct),
                DraftingTasks.Review => await ReviewSourcesAsync(request, limits, pseudo, ct),
                DraftingTasks.ExerciseScenario or DraftingTasks.SituationReport or DraftingTasks.ExerciseFeedback =>
                    await ExerciseSourcesAsync(request, pseudo, ct),
                _ => throw new Refused($"Tâche inconnue : « {request.Task} »."),
            };
            await DeclareAccountsAsync(request, sources, pseudo, ct);
            // RED-08 : un article publié est lu de toute l'organisation ; ses comptes et courriels ne sont jamais rétablis.
            if (request.Task == DraftingTasks.Article) pseudo.Hold(Pseudonymizer.Account, Pseudonymizer.Mail);

            var result = await model.RunAsync(DraftingTasks.Task(request.Task, sources), pseudo, ct);
            (schema, facts) = (result.Call.Rejected - result.RejectedFacts, result.RejectedFacts);
            if (result.Call.Outcome is LanguageModelClient.Error or LanguageModelClient.Timeout)
                throw new Refused(result.Call.Error ?? "Modèle de langage en échec.");
            if (result.Output is not { } output)
                throw new Refused($"Brouillon écarté deux fois : {result.Call.Error}");

            var draft = DraftingTasks.Read(request.Task, output, pseudo, sources, request.PerimeterName);
            if (!await api.ProposeAsync(new ProposalInput(FeatureKey, request.TargetType, request.TargetId, DraftingTasks.Field(request.Task), draft.Value, draft.Reasons,
                    draft.Cited, null, request.Id), ct))
                throw new Refused("Brouillon refusé par l'API (demande finie, fiche disparue ou valeur hors bornes).");
            // Le dépôt a terminé la demande ; ce compte rendu n'apporte plus que les brouillons écartés (RED-11).
            await api.ReportDraftingAsync(request.Id, new DraftingReport("Terminée", null, schema, facts), ct);
        }
        catch (Refused refused)
        {
            await api.ReportDraftingAsync(request.Id, new DraftingReport("En échec", Cut(refused.Message), schema, facts), ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException && !ct.IsCancellationRequested)
        {
            log.LogWarning("Demande de brouillon {Id} en échec : {Error}", request.Id, ex.Message.Split('\n')[0]);
            await api.ReportDraftingAsync(request.Id, new DraftingReport("En échec", Cut($"Lecture ou dépôt impossible : {ex.Message.Split('\n')[0]}"),
                schema, facts), ct);
        }
    }

    private static string Cut(string reason) => reason.Length <= 500 ? reason : reason[..497] + "…";

    /// <summary>Noms soumis à l'annuaire par demande, au plus (la borne de l'API).</summary>
    public const int MaxAccountNames = 50;

    /// <summary>
    /// RED-08, OPT-24 : un nom <c>prenom.nom</c> des sources que l'annuaire connaît est un compte, pas un nom d'hôte : déclaré
    /// comme tel, il part sous un jeton COMPTE et n'est jamais rétabli dans un article. Annuaire injoignable : un article ne
    /// part pas (la demande passe En échec, à refaire) ; une revue, dont rien n'est retenu, part avec les seuls motifs.
    /// </summary>
    private async Task DeclareAccountsAsync(DraftingRequestData request, DraftSources sources, Pseudonymizer pseudo, CancellationToken ct)
    {
        var names = Pseudonymizer.AccountCandidates(sources.Text, MaxAccountNames);
        if (names.Count == 0) return;
        var accounts = await api.DraftAccountsAsync(request.Id, names, ct);
        if (accounts is null && request.Task == DraftingTasks.Article)
            throw new Refused("Annuaire injoignable : les comptes cités par l'incident ne peuvent pas être vérifiés avant l'envoi au modèle (RED-08). Refaire la demande plus tard.");
        foreach (var account in accounts ?? []) pseudo.Declare(Pseudonymizer.Account, account);
    }

    /// <summary>
    /// SCM-50, SCM-51 : les sources d'un brouillon sur un exercice, dressées par l'API avec les droits du demandeur ; les
    /// personnes et les composants qu'elles nomment se déclarent au pseudonymiseur.
    /// </summary>
    private async Task<DraftSources> ExerciseSourcesAsync(DraftingRequestData r, Pseudonymizer pseudo, CancellationToken ct)
    {
        if (await api.DraftExerciseAsync(r.Id, ct) is not { Text.Length: > 0 } data)
            throw new Refused("Exercice introuvable, hors des périmètres du demandeur, ou qui n'est plus dans l'état que la tâche demande.");
        return DraftingSources.Exercise(data, pseudo);
    }

    /// <summary>RED-01, RED-05 : l'incident résolu et ses commentaires, tels que le demandeur les voit.</summary>
    private async Task<DraftSources> ArticleSourcesAsync(DraftingRequestData r, DraftingLimits limits, Pseudonymizer pseudo, CancellationToken ct)
    {
        var read = await api.DraftRecordAsync(r.Id, "incident", r.TargetId, ct);
        if (read?.Incident is not { } incident) throw new Refused("Incident introuvable, ou hors des périmètres du demandeur.");
        if (string.IsNullOrWhiteSpace(incident.Resolution)) throw new Refused("La résolution de l'incident n'est pas renseignée.");
        var comments = await api.DraftCommentsAsync(r.Id, "incident", incident.Id, ct);
        return DraftingSources.Article(incident, comments, limits, pseudo);
    }

    /// <summary>
    /// RED-01, RED-05 : le problème et chacun de ses incidents majeurs que le demandeur voit — journal d'audit, enfants visibles
    /// et leur rattachement, commentaires. Un incident ou un enfant qu'il ne voit pas n'entre pas dans les sources (RED-03).
    /// </summary>
    private async Task<DraftSources> ReviewSourcesAsync(DraftingRequestData r, DraftingLimits limits, Pseudonymizer pseudo, CancellationToken ct)
    {
        var read = await api.DraftRecordAsync(r.Id, "problem", r.TargetId, ct);
        if (read?.Problem is not { } problem) throw new Refused("Problème introuvable, ou hors des périmètres du demandeur.");
        var majors = new List<DraftingSources.Major>();
        foreach (var link in (read.Links ?? []).Where(l => l.Type == "incident").OrderBy(l => l.Id))
        {
            if (majors.Count == DraftingSources.MaxMajors) break;
            var source = await api.DraftRecordAsync(r.Id, "incident", link.Id, ct);
            if (source?.Incident is not { IsMajor: true } incident) continue;
            var children = new List<DraftIncident>();
            var attached = new Dictionary<int, DateTime>();
            foreach (var childId in (source.ChildIds ?? []).Take(DraftingSources.MaxChildrenRead))
            {
                if ((await api.DraftRecordAsync(r.Id, "incident", childId, ct))?.Incident is not { } child) continue;
                children.Add(child);
                // Le rattachement : la dernière ligne de son journal qui le relie à cet incident majeur (INC-16, champ
                // « incident parent », références de l'ancien et du nouveau parent).
                if ((await api.DraftHistoryAsync(r.Id, "incident", childId, ct)).LastOrDefault(h => h.Field == DraftingSources.ParentField
                        && h.NewValue == incident.Reference) is { } line)
                    attached[childId] = line.At;
            }
            majors.Add(new DraftingSources.Major(incident, await api.DraftHistoryAsync(r.Id, "incident", incident.Id, ct), children, attached,
                await api.DraftCommentsAsync(r.Id, "incident", incident.Id, ct)));
        }
        if (majors.Count == 0) throw new Refused("Aucun incident majeur relié au problème n'est visible du demandeur.");
        return DraftingSources.Review(problem, majors, limits, DraftingSources.Zone(r.TimeZone), pseudo);
    }
}
