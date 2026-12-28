using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Tafarina.Features.AssistedDrafting;
using Tafarina.Features.Host;
using Tafarina.Features.LanguageModel;

namespace Tafarina.Features.Tests;

/// <summary>
/// SCM-50, SCM-51 : les trois tâches de la continuité des services, en fonctions pures — forme de la sortie, faits
/// vérifiés, lecture du brouillon — puis de bout en bout dans le conteneur.
/// </summary>
public class ExerciseDraftingTests(FakeDraftingApi api) : IClassFixture<FakeDraftingApi>
{
    private const string Text = """
        Exercice EXE-2027-0001 : Reprise de la messagerie
        Type : Reprise · Format : Simulation · Nature du scénario : Perte d'un site · Statut : En cours
        Dates et heures dans le fuseau Europe/Paris, au format JJ/MM/AAAA HH:mm.
        Départ de l'opération (T0) : 10/03/2027 09:00
        Point établi le : 10/03/2027 12:00 · Temps écoulé depuis T0 : 3 h
        Avancement : 1 étapes faites sur 3
        Étapes en cours : 1
        - srv-mail-01, lancée le 10/03/2027 09:30, durée prévue 2 h, en retard, par Tiana Rakoto
        Services visés :
        - SVC-2027-0007 Messagerie — criticité Élevée, RTO cible 4 h, soit une reprise attendue au plus tard le 10/03/2027 13:00 ; état : en risque, reprise projetée le 10/03/2027 13:30
        Dernières entrées du journal, de la plus ancienne à la plus récente :
        - 10/03/2027 11:00 — [Décision] Bascule sur le site de secours, décidée par Lova Rabe.
        """;

    private static ExerciseDraftData Data => new(Text, ["Lova Rabe", "lova.rabe", "Tiana Rakoto"], ["srv-mail-01"],
        [new DraftCitable("EXE-2027-0001", "exercise", 1), new DraftCitable("SVC-2027-0007", "service", 7)], "Europe/Paris");

    private static JsonElement Json(object o) => JsonSerializer.SerializeToElement(o);

    [Fact]
    public void SCM_51_les_personnes_et_les_composants_des_sources_ne_partent_pas_en_clair()
    {
        var pseudo = new Pseudonymizer();
        var sources = DraftingSources.Exercise(Data, pseudo);
        var sent = pseudo.Apply(sources.Text);
        foreach (var secret in new[] { "Lova Rabe", "Tiana Rakoto", "srv-mail-01" }) Assert.DoesNotContain(secret, sent);
        Assert.Contains("HOTE_1", sent);
        Assert.Equal(new CitedRef("service", 7), sources.Records["SVC-2027-0007"]);
        Assert.False(sources.WorkNotes);
    }

    [Fact]
    public void SCM_51_point_de_situation_une_reprise_a_une_heure_absente_des_sources_est_ecartee()
    {
        var sources = DraftingSources.Exercise(Data, new Pseudonymizer());
        var task = DraftingTasks.Task(DraftingTasks.SituationReport, sources);
        Assert.Equal((DraftingTasks.SituationReport, true), (task.Name, task.Priority));

        var sound = Json(new
        {
            point = "À 12:00 le 10/03/2027, 1 étape est faite sur 3 ; srv-mail-01 est en retard. La messagerie (SVC-2027-0007) est en risque : "
                + "reprise projetée le 10/03/2027 13:30, pour un RTO cible de 4 h. Décision de 11:00 : bascule sur le site de secours.",
            references = new[] { "SVC-2027-0007" },
        });
        Assert.Null(task.Check!(sound));
        Assert.Null(task.Facts!(sound));
        // L'heure de reprise annoncée n'est pas dans les sources.
        Assert.Contains("Fait absent des sources", task.Facts(Json(new { point = "La messagerie sera reprise le 10/03/2027 12:45.", references = Array.Empty<string>() })));
        // Une durée convertie non plus, ni une fiche que les sources ne portent pas.
        Assert.Contains("Fait absent des sources", task.Facts(Json(new { point = "Il reste 90 minutes avant l'échéance.", references = Array.Empty<string>() })));
        Assert.Contains("référence", task.Facts(Json(new { point = "Opération en cours.", references = new[] { "INC-2027-0099" } })));
        Assert.Equal("Point de situation vide.", task.Check(Json(new { point = " ", references = Array.Empty<string>() })));

        var draft = DraftingTasks.Read(DraftingTasks.SituationReport, sound, new Pseudonymizer(), sources, null);
        Assert.StartsWith("À 12:00 le 10/03/2027", draft.Value);
        Assert.Equal([new CitedRef("service", 7)], draft.Cited);
        Assert.Equal("situationReport", DraftingTasks.Field(DraftingTasks.SituationReport));
    }

    [Fact]
    public void SCM_50_scenario_forme_et_lecture_la_chronologie_rejoint_le_scenario_sous_son_intertitre()
    {
        var sources = DraftingSources.Exercise(Data, new Pseudonymizer());
        var task = DraftingTasks.Task(DraftingTasks.ExerciseScenario, sources);
        object Output(string[] objectives, string[] events) => new
        {
            scenario = "Le site principal est perdu ; la messagerie (SVC-2027-0007) est indisponible.", objectifs = objectives, chronologie = events,
            references = new[] { "SVC-2027-0007" },
        };
        Assert.Equal("Aucun objectif.", task.Check!(Json(Output([" "], ["Perte du site.", "Appel de l'astreinte."]))));
        Assert.Equal("Chronologie : deux événements au moins.", task.Check(Json(Output(["Tenir le RTO cible de 4 h."], ["Perte du site."]))));
        var sound = Json(Output(["Tenir le RTO cible de 4 h.", "- Vérifier la bascule."], ["Perte du site.", "Appel de l'astreinte."]));
        Assert.Null(task.Check(sound));
        Assert.Null(task.Facts!(sound));
        // Un horaire inventé dans la chronologie est un fait absent des sources.
        Assert.Contains("Fait absent des sources", task.Facts(Json(Output(["Tenir le RTO."], ["À 14:20, perte du site.", "Appel de l'astreinte."]))));

        var draft = DraftingTasks.Read(DraftingTasks.ExerciseScenario, sound, new Pseudonymizer(), sources, null);
        var value = JsonDocument.Parse(draft.Value).RootElement;
        Assert.Equal(["scenario", "objectives"], value.EnumerateObject().Select(p => p.Name));
        Assert.Equal("Le site principal est perdu ; la messagerie (SVC-2027-0007) est indisponible.\n\n### Chronologie des événements\n\n- Perte du site.\n- Appel de l'astreinte.",
            value.GetProperty("scenario").GetString());
        Assert.Equal("- Tenir le RTO cible de 4 h.\n- Vérifier la bascule.", value.GetProperty("objectives").GetString());
        // Les accents s'écrivent tels quels : la valeur garde la longueur de son texte.
        Assert.Contains("événements", draft.Value);
    }

    [Fact]
    public void SCM_50_retour_d_experience_ses_trois_parties_dans_l_ordre()
    {
        var sources = DraftingSources.Exercise(Data, new Pseudonymizer());
        var task = DraftingTasks.Task(DraftingTasks.ExerciseFeedback, sources);
        string Parts(params int[] order) => string.Join("\n\n", order.Select(i => $"{DraftingTasks.FeedbackParts[i]}\n\nRien à signaler."));
        Assert.Null(task.Check!(Json(new { retour = Parts(0, 1, 2), references = Array.Empty<string>() })));
        Assert.Equal("Partie manquante : ### Ce qui change.", task.Check(Json(new { retour = Parts(0, 1), references = Array.Empty<string>() })));
        Assert.Equal("Parties dans le désordre.", task.Check(Json(new { retour = Parts(1, 0, 2), references = Array.Empty<string>() })));
        Assert.Equal("feedback", DraftingTasks.Field(DraftingTasks.ExerciseFeedback));
    }

    private static long eventId = 10_000;

    private WebApplicationFactory<Program> Container() => new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
    {
        b.UseSetting("Features:Token", FakeInternalApi.Token);
        b.UseSetting("Api:Url", api.Url);
        b.UseSetting("Events:PollMilliseconds", "50");
        b.UseSetting("Events:IdleMilliseconds", "100");
    });

    private void Request(int id, string task)
    {
        api.Requests[id] = new()
        {
            ["id"] = id, ["task"] = task, ["targetType"] = "exercise", ["targetId"] = 1, ["perimeterId"] = 7, ["perimeterName"] = "Siège",
            ["status"] = "Demandée", ["requestedAt"] = DateTime.UtcNow, ["timeZone"] = "Europe/Paris",
            ["limits"] = new { comments = 20, commentChars = 1000, commentsChars = 8000 },
        };
        api.Events.Enqueue(new
        {
            id = Interlocked.Increment(ref eventId), type = "drafting.requested", entityType = "drafting-request", entityId = id,
            perimeterId = 7, at = DateTime.UtcNow
        });
    }

    private async Task<JsonElement?> FinalReport(int id)
    {
        for (var i = 0; i < 200; i++)
        {
            var last = api.Reports.Where(r => r.Id == id).Select(r => r.Report).LastOrDefault();
            if (last.ValueKind == JsonValueKind.Object && last.GetProperty("status").GetString() is "Terminée" or "En échec") return last;
            await Task.Delay(50);
        }
        return null;
    }

    [Fact]
    public async Task SCM_51_de_bout_en_bout_un_point_ecarte_pour_un_fait_absent_puis_conforme_au_second_essai_et_un_exercice_sorti_de_l_etat_voulu()
    {
        api.Exercises[901] = new { text = Text, people = Data.People, hosts = Data.Hosts, records = Data.Records, timeZone = "Europe/Paris" };
        // Premier essai : une reprise annoncée à une heure absente des sources ; second essai : conforme, le composant sous son jeton.
        api.Replies.Enqueue(JsonSerializer.Serialize(new { point = "Reprise de la messagerie le 10/03/2027 12:45.", references = Array.Empty<string>() }));
        api.Replies.Enqueue(JsonSerializer.Serialize(new
        {
            point = "HOTE_1 est en retard ; reprise projetée le 10/03/2027 13:30 pour SVC-2027-0007.", references = new[] { "SVC-2027-0007" },
        }));
        Request(901, DraftingTasks.SituationReport);
        using var container = Container();
        container.CreateClient();
        var report = await FinalReport(901);
        Assert.NotNull(report);
        Assert.Equal(("Terminée", 1), (report.Value.GetProperty("status").GetString(), report.Value.GetProperty("discardedFacts").GetInt32()));
        var proposal = api.Proposals.Single(p => p.GetProperty("requestId").GetInt32() == 901);
        Assert.Equal(("exercise", "situationReport"), (proposal.GetProperty("targetType").GetString(), proposal.GetProperty("field").GetString()));
        Assert.Equal("srv-mail-01 est en retard ; reprise projetée le 10/03/2027 13:30 pour SVC-2027-0007.", proposal.GetProperty("after").GetString());
        // Ce qui est parti au modèle ne nomme ni le composant ni les personnes.
        var sent = api.ModelRequests.Last().GetRawText();
        Assert.DoesNotContain("srv-mail-01", sent);
        Assert.DoesNotContain("Tiana Rakoto", sent);

        // L'opération finie entre-temps : l'API ne sert plus les sources, la demande passe En échec avec son motif.
        Request(902, DraftingTasks.SituationReport);
        var failed = await FinalReport(902);
        Assert.NotNull(failed);
        Assert.Equal("En échec", failed.Value.GetProperty("status").GetString());
        Assert.Contains("n'est plus dans l'état", failed.Value.GetProperty("reason").GetString());
    }
}
