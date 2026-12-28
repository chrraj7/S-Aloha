using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting.Internal;
using Tafarina.Api.Core.Observability;

namespace Tafarina.Api.Tests;

/// <summary>O2 (ADR-0017) : identifiant de trace renvoyé au client, format du journal.</summary>
[Collection("api")]
public class ObservabilityTests(ApiFixture api)
{
    [Fact]
    public async Task O2_chaque_reponse_porte_son_identifiant_de_trace_W3C()
    {
        var res = await api.Client("User", "o2.user").GetAsync("/api/incidents");
        var traceparent = Assert.Single(res.Headers.GetValues("traceparent"));
        Assert.Matches(new Regex("^00-[0-9a-f]{32}-[0-9a-f]{16}-[0-9a-f]{2}$"), traceparent);
        // Deux requêtes, deux traces.
        var other = Assert.Single((await api.Client("User", "o2.user").GetAsync("/api/incidents")).Headers.GetValues("traceparent"));
        Assert.NotEqual(traceparent.Split('-')[1], other.Split('-')[1]);
        // Une réponse refusée aussi : c'est souvent celle qu'on signale.
        Assert.True((await api.AnonymousClient().GetAsync("/api/incidents")).Headers.Contains("traceparent"));
    }

    [Theory]
    [InlineData(null, "Production", true)]
    [InlineData(null, "Development", false)]
    [InlineData("json", "Development", true)]
    [InlineData("TEXT", "Production", false)]
    public void O2_journal_JSON_hors_developpement_sauf_reglage(string? format, string env, bool json)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Logging:Format"] = format }).Build();
        Assert.Equal(json, Telemetry.JsonLogs(config, new HostingEnvironment { EnvironmentName = env }));
    }

    /// <summary>
    /// #824 : chaque commande SQL écrite au niveau Information noyait le journal (56 lignes par seconde
    /// pendant une indexation). Les erreurs de commande restent écrites (niveau Error).
    /// </summary>
    [Fact]
    public void O2_le_journal_n_ecrit_pas_chaque_commande_SQL()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "backend", "appsettings.json"))) dir = dir.Parent;
        Assert.NotNull(dir);
        var config = new ConfigurationBuilder().AddJsonFile(Path.Combine(dir.FullName, "backend", "appsettings.json")).Build();
        Assert.Equal("Warning", config["Logging:LogLevel:Microsoft.EntityFrameworkCore.Database.Command"]);
        Assert.Equal("Information", config["Logging:LogLevel:Default"]);
    }

    // ADR-0033 : la source des traces et les mesures portent le nom du produit. Un tableau de bord
    // ou une alerte les désigne par ce nom : il ne change pas sans que ce test le dise.
    [Fact]
    public void O2_la_source_et_les_mesures_portent_le_nom_du_produit()
    {
        Assert.Equal("Tafarina", Telemetry.Name);
        Assert.Equal("Tafarina", Telemetry.Source.Name);
        Assert.Equal("Tafarina", Telemetry.Meter.Name);
        Assert.Equal("tafarina.directory.login.duration", Telemetry.DirectoryLogin.Name);
        Assert.Equal("tafarina.discovery.runs", Telemetry.DiscoveryRuns.Name);
        Assert.Equal("tafarina.discovery.assets", Telemetry.DiscoveredAssets.Name);
        Assert.Equal("tafarina.notifications", Telemetry.Notifications.Name);
    }
}
