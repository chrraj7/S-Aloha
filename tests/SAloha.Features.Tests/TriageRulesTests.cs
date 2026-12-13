using SAloha.Features.Host;
using SAloha.Features.TicketTriage;

namespace SAloha.Features.Tests;

/// <summary>Rules of assisted ticket triage: neighbours' vote (TRI-03), impact (TRI-04), reasons (TRI-08).</summary>
public class TriageRulesTests
{
    private static readonly TriageSettings Defaults = new();
    private static readonly List<ServiceData> Services =
    [
        new(1, "SVC-1", "Messagerie", "In service", "High"),
        new(2, "SVC-2", "Network", "In service", "Medium"),
        new(3, "SVC-3", "Ancien intranet", "Retired", "Low"),
    ];
    private static readonly List<CategoryData> Categories = [new("Messagerie", true), new("Network", true), new("Téléphonie", false)];

    private static int next = 100;

    private static IncidentData Incident(string? category = null, int? service = null, string? group = null, string? user = null,
        string impact = "Medium", string status = "Resolved") =>
        new(next++, 1, $"INC-{next}", "Voisin", "", status, category, service, impact,
            group is not null ? "Group" : user is not null ? "User" : null, group ?? user, group is null ? user : $"Groupe {group}");

    private static SimilarResult Similar(bool semantic, params IncidentData[] neighbours) =>
        new(semantic, neighbours.Select(n => new Neighbour(0.5, true, semantic, n)).ToList());

    private static IReadOnlyList<Suggestion> Suggest(IncidentData draft, SimilarResult similar, List<CiData>? cis = null, List<CategoryData>? categories = null) =>
        TriageRules.Suggest(draft, similar, Services, categories ?? Categories, cis ?? [], Defaults);

    private static IncidentData Draft(string? category = null, int? service = null, string impact = "Medium", string? ownerType = null, string? owner = null) =>
        new(1, 1, "INC-1", "Outlook ne reçoit plus les courriels", "", "New", category, service, impact, ownerType, owner, owner);

    [Fact]
    public void TRI_03_seven_neighbours_out_of_ten_suggest_the_category_with_its_reason()
    {
        var neighbours = Enumerable.Range(0, 7).Select(_ => Incident("Messagerie")).Concat(Enumerable.Range(0, 3).Select(_ => Incident("Network"))).ToArray();
        var category = Suggest(Draft(), Similar(true, neighbours)).Single(s => s.Field == "category");
        Assert.Equal("Messagerie", category.Value);
        // TRI-08: the reason says why and cites the neighbours that voted.
        Assert.Equal("7 of the 10 closest resolved incidents have the category Messagerie", category.Reasons);
        Assert.Equal(neighbours.Take(7).Select(n => new CitedRef("incident", n.Id)), category.Cited);
        Assert.Equal(0.7, category.Confidence);

        // Only two voters: nothing. Tie at the top: nothing. Already the entered value: nothing.
        Assert.DoesNotContain(Suggest(Draft(), Similar(true, Incident("Messagerie"), Incident("Messagerie"), Incident())), s => s.Field == "category");
        Assert.DoesNotContain(Suggest(Draft(), Similar(true, [.. Enumerable.Range(0, 3).Select(_ => Incident("Messagerie")),
            .. Enumerable.Range(0, 3).Select(_ => Incident("Network"))])), s => s.Field == "category");
        Assert.DoesNotContain(Suggest(Draft("messagerie"), Similar(true, neighbours)), s => s.Field == "category");
        // Less than half of the voters: nothing (3 out of 7, free entry: all categories vote).
        Assert.DoesNotContain(Suggest(Draft(), Similar(true, [.. Enumerable.Range(0, 3).Select(_ => Incident("Messagerie")),
            Incident("Network"), Incident("Network"), Incident("Téléphonie"), Incident("Other")]), categories: []), s => s.Field == "category");
    }

    [Fact]
    public void TRI_03_only_an_active_category_votes_except_when_the_practice_has_none()
    {
        var inactive = Enumerable.Range(0, 4).Select(_ => Incident("téléphonie")).ToArray();
        Assert.DoesNotContain(Suggest(Draft(), Similar(true, inactive)), s => s.Field == "category");
        // ADM-51: without an active category, entry is free, and so is the vote; case does not split the votes.
        var free = Suggest(Draft(), Similar(true, [Incident("Imprimantes"), Incident("imprimantes"), Incident("Imprimantes")]), categories: []);
        Assert.Equal("Imprimantes", free.Single(s => s.Field == "category").Value);
        // An active category is brought back to its exact name.
        var exact = Suggest(Draft(), Similar(true, [Incident("messagerie"), Incident("MESSAGERIE"), Incident("Messagerie")]));
        Assert.Equal("Messagerie", exact.Single(s => s.Field == "category").Value);
    }

    [Fact]
    public void TRI_03_service_in_service_and_owner_group_by_vote()
    {
        var neighbours = new[]
        {
            Incident(service: 1, group: "GRP-MESSAGERIE"), Incident(service: 1, group: "GRP-MESSAGERIE"), Incident(service: 1, group: "GRP-MESSAGERIE"),
            Incident(service: 3, user: "hery.rakoto"), Incident(service: 3, user: "hery.rakoto"), Incident(service: 3, user: "lova.rabe"),
        };
        var suggestions = Suggest(Draft(), Similar(false, neighbours));
        // The retired service does not vote: 3 votes out of 3 voters for Messagerie.
        var service = suggestions.Single(s => s.Field == "serviceId");
        Assert.Equal("1", service.Value);
        // Without an embedding service, the reason says so (TRI-03, TRI-08).
        Assert.Equal("3 of the 6 closest resolved incidents have the service Messagerie (by words only)", service.Reasons);
        // A neighbour assigned to a person does not vote for the group.
        var group = suggestions.Single(s => s.Field == "owner");
        Assert.Equal("GRP-MESSAGERIE", group.Value);
        Assert.Equal("3 of the 6 closest resolved incidents were handled by Groupe GRP-MESSAGERIE (by words only)", group.Reasons);
        // Already assigned to this group, or already on this service: nothing.
        var already = Suggest(Draft(service: 1, ownerType: "Group", owner: "grp-messagerie"), Similar(false, neighbours));
        Assert.DoesNotContain(already, s => s.Field is "serviceId" or "owner");
    }

    [Fact]
    public void TRI_03_only_the_ten_closest_vote()
    {
        var far = Enumerable.Range(0, 10).Select(_ => Incident("Network")).ToList();
        var near = Enumerable.Range(0, 4).Select(_ => Incident("Messagerie")).ToList();
        var only = Suggest(Draft(), Similar(true, [.. near, .. far])).Single(s => s.Field == "category");
        Assert.Equal("Network", only.Value);
        Assert.StartsWith("6 of the 10 ", only.Reasons);
    }

    [Fact]
    public void TRI_04_the_impact_follows_the_highest_criticality_of_the_service_or_of_a_linked_CI()
    {
        // Messagerie service, High criticality → High.
        var byService = Assert.Single(Suggest(Draft(service: 1), Similar(true)));
        Assert.Equal(("impact", "High", "service Messagerie, criticality High"), (byService.Field, byService.Value, byService.Reasons));
        Assert.Equal([new CitedRef("service", 1)], byService.Cited);

        // Réseau service (Medium) but a linked Vital CI: the highest wins; the CI is cited, not named (TRI-11).
        var byCi = Assert.Single(Suggest(Draft(service: 2, impact: "Low"), Similar(true), [new(7, "CI-7", "Exchange", "Vital"), new(8, "CI-8", "Poste", "Minor")]));
        Assert.Equal(("High", "linked CI with criticality Vital"), (byCi.Value, byCi.Reasons));
        Assert.Equal([new CitedRef("ci", 7)], byCi.Cited);
        Assert.DoesNotContain("Exchange", byCi.Reasons);

        // The suggested value can be lower than the entered one; equal, nothing; without a known criticality, nothing.
        Assert.Equal("Medium", Assert.Single(Suggest(Draft(service: 2, impact: "High"), Similar(true))).Value);
        Assert.Empty(Suggest(Draft(service: 1, impact: "High"), Similar(true)));
        Assert.Empty(Suggest(Draft(), Similar(true), [new(9, "CI-9", "Server", null)]));
    }

    [Fact]
    public void TRI_13_a_switched_off_suggestion_is_no_longer_proposed_and_the_thresholds_can_be_set()
    {
        var neighbours = Enumerable.Range(0, 7).Select(_ => Incident("Messagerie", service: 1)).Concat(Enumerable.Range(0, 3).Select(_ => Incident("Network"))).ToArray();
        IReadOnlyList<Suggestion> With(TriageSettings settings, IncidentData? draft = null, OutageGroup? outage = null) =>
            TriageRules.Suggest(draft ?? Draft(service: 1), Similar(true, neighbours), Services, Categories, [], settings, outage);
        Assert.Contains(With(Defaults), s => s.Field == "category");
        Assert.DoesNotContain(With(Defaults with { Category = false }), s => s.Field == "category");
        Assert.Contains(With(Defaults), s => s.Field == "impact");
        Assert.DoesNotContain(With(Defaults with { Impact = false }), s => s.Field == "impact");
        // Minimum share of 80 %: 7 votes out of 10 are no longer enough.
        Assert.DoesNotContain(With(Defaults with { MinShare = 0.8 }), s => s.Field == "category");
        // Five neighbours: only the five closest vote (5 out of 5).
        Assert.StartsWith("5 of the 5 ", With(Defaults with { Neighbours = 5 }).Single(s => s.Field == "category").Reasons);
        // Probable outage switched off: the impact comes only from the criticality.
        var outage = new OutageGroup(1, [2, 3], "service", 1, "3 open incidents on the service Messagerie");
        Assert.Equal("Probable outage: 3 open incidents on the service Messagerie",
            With(Defaults, Draft(service: 2), outage).Single(s => s.Field == "impact").Reasons);
        Assert.Equal("service Network, criticality Medium", With(Defaults with { Outage = false }, Draft(service: 2, impact: "Low"), outage)
            .Single(s => s.Field == "impact").Reasons);
    }
}
