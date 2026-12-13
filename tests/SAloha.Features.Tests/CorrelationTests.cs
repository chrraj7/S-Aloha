using SAloha.Features.Host;
using SAloha.Features.TicketTriage;

namespace SAloha.Features.Tests;

/// <summary>Correlation of assisted triage: by rules (TRI-05), by meaning (TRI-06), probable outages (TRI-07, TRI-11).</summary>
public class CorrelationTests
{
    private static readonly CorrelationSettings Defaults = new();
    private static readonly DateTime T0 = new(2026, 11, 23, 9, 12, 0, DateTimeKind.Utc);
    private static readonly Dictionary<int, string> Titles = new() { [1] = "Messagerie" };

    private static OpenEntry Entry(int id, int minutes, int perimeter = 1, int? service = null, int[]? cis = null, float[]? vector = null) =>
        new(id, perimeter, service, cis ?? [], T0.AddMinutes(minutes), "New", "Medium", $"Incident {id}", vector);

    private static float[] V(params float[] v) => EmbeddingClient.Normalize(v);

    [Fact]
    public void TRI_05_same_service_or_same_CI_within_the_window_and_the_same_perimeter()
    {
        Assert.True(OpenIncidents.Linked(Entry(1, 0, service: 1), Entry(2, 59, service: 1), Defaults));
        Assert.True(OpenIncidents.Linked(Entry(1, 0, cis: [7, 8]), Entry(2, 30, cis: [8]), Defaults));
        Assert.False(OpenIncidents.Linked(Entry(1, 0, service: 1), Entry(2, 61, service: 1), Defaults));                 // outside the window
        Assert.False(OpenIncidents.Linked(Entry(1, 0, service: 1), Entry(2, 10, perimeter: 2, service: 1), Defaults));   // another perimeter
        Assert.False(OpenIncidents.Linked(Entry(1, 0, service: 1), Entry(2, 10, service: 2), Defaults));
        Assert.False(OpenIncidents.Linked(Entry(1, 0), Entry(2, 10), Defaults));                                         // neither service nor CI
        // The window can be set (Triage:CorrelationWindowMinutes, TRI-13).
        Assert.True(OpenIncidents.Linked(Entry(1, 0, service: 1), Entry(2, 90, service: 1), Defaults with { WindowMinutes = 120 }));
    }

    [Fact]
    public void TRI_06_by_meaning_above_the_threshold_without_a_shared_service()
    {
        var vpn1 = Entry(1, 0, vector: V(1, 0.2f, 0));
        var vpn2 = Entry(2, 15, vector: V(1, 0.1f, 0.1f));
        var other = Entry(3, 5, vector: V(0, 0, 1));
        Assert.True(OpenIncidents.Links(vpn1, vpn2, Defaults).Sens);
        Assert.False(OpenIncidents.Linked(vpn1, other, Defaults));
        // Without a vector (embedding service missing), only TRI-05 applies.
        Assert.False(OpenIncidents.Linked(vpn1 with { Vector = null }, vpn2, Defaults));
        Assert.False(OpenIncidents.Linked(vpn1, vpn2, Defaults with { MinSimilarity = 0.999 }));
    }

    [Fact]
    public void TRI_07_three_linked_incidents_form_a_probable_outage_of_a_single_perimeter()
    {
        // TRI-05 scenario: three open incidents on Messagerie within 20 minutes in Siège; a fourth one in Usine.
        var siege = new[] { Entry(10, 0, service: 1), Entry(11, 10, service: 1), Entry(12, 20, service: 1), Entry(13, 300, service: 1) };
        var outage = Assert.Single(OpenIncidents.Outages(siege, Defaults, Titles));
        Assert.Equal([10, 11, 12], outage.Members);                     // from the oldest to the most recent; the fourth one, outside the window
        Assert.Equal(("service", (int?)1, "3 open incidents on the service Messagerie"), (outage.Basis, outage.ServiceId, outage.Reasons));
        Assert.Empty(OpenIncidents.Outages(siege.Take(2).ToList(), Defaults, Titles));   // two are not enough
        Assert.Single(OpenIncidents.Outages(siege.Take(2).ToList(), Defaults with { OutageThreshold = 2 }, Titles));

        // Linked step by step through a shared CI.
        var byCi = new[] { Entry(20, 0, cis: [5]), Entry(21, 30, cis: [5, 6]), Entry(22, 50, cis: [5]) };
        Assert.Equal(("ci", "3 open incidents linked to the same CI"), (OpenIncidents.Outages(byCi, Defaults, Titles).Single().Basis,
            OpenIncidents.Outages(byCi, Defaults, Titles).Single().Reasons));

        // By meaning alone; a mixed link (service, then meaning) says it differently.
        var bySens = new[] { Entry(30, 0, vector: V(1, 0)), Entry(31, 5, vector: V(1, 0.1f)), Entry(32, 9, vector: V(1, 0.05f)) };
        Assert.Equal("3 open incidents with similar descriptions", OpenIncidents.Outages(bySens, Defaults, Titles).Single().Reasons);
        var mixed = new[] { Entry(40, 0, service: 1, vector: V(0, 1)), Entry(41, 5, service: 1, vector: V(1, 0)), Entry(42, 9, vector: V(1, 0.01f)) };
        Assert.Equal("3 open incidents related by their service, a CI or their description", OpenIncidents.Outages(mixed, Defaults, Titles).Single().Reasons);
    }
}
