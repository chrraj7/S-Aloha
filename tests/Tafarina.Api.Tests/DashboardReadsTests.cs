using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;

namespace Tafarina.Api.Tests;

/// <summary>
/// #956 : le tableau de bord ne charge plus tous les incidents à chaque ouverture. Chaque onglet lit en une fois, et
/// dans la base, les seuls incidents dont ses indicateurs ont besoin (ouverts, ou de la période), et seulement les
/// colonnes qu'ils lisent : jamais la description, la résolution ni les motifs. Les indicateurs eux-mêmes sont
/// couverts par <see cref="DashboardTests"/>.
/// </summary>
[Collection("api")]
public class DashboardReadsTests(ApiFixture api)
{
    [Theory]
    [InlineData("overview")]
    [InlineData("incidents")]
    [InlineData("compliance")]
    public async Task Un_onglet_lit_les_incidents_une_fois_filtres_par_la_base_sans_leurs_textes(string tab)
    {
        var admin = api.Client("Admin", "rep956.admin");
        (await admin.GetAsync("/api/problems")).EnsureSuccessStatusCode();
        using var sql = new SqlLog(api);
        (await admin.GetAsync($"/api/reports/dashboard/{tab}")).EnsureSuccessStatusCode();
        // La lecture de la liste : celle qui ramène la priorité des incidents (les autres ne lisent qu'un identifiant
        // ou une date, pour des incidents déjà choisis).
        var reads = sql.Commands.Where(c => c.Contains("FROM \"Incidents\"") && c.Contains("\"Priority\"")).ToList();
        var read = Assert.Single(reads);
        Assert.DoesNotContain("\"Description\"", read);
        Assert.DoesNotContain("\"Resolution\"", read);
        Assert.DoesNotContain("Reason\"", read);
        // Filtrée dans la base, par la période (et l'état ouvert, selon l'onglet).
        Assert.Contains("\"ResolvedAt\" >=", read);
    }

    /// <summary>Texte des commandes SQL envoyées à la base du test pendant sa durée de vie.</summary>
    private sealed class SqlLog : IObserver<DiagnosticListener>, IObserver<KeyValuePair<string, object?>>, IDisposable
    {
        private readonly NpgsqlConnectionStringBuilder _db;
        private readonly List<IDisposable> _subscriptions = [];
        private readonly List<string> _commands = [];

        public SqlLog(ApiFixture api)
        {
            using var db = api.Database();
            _db = new NpgsqlConnectionStringBuilder(db.Database.GetConnectionString());
            _subscriptions.Add(DiagnosticListener.AllListeners.Subscribe(this));
        }

        public List<string> Commands { get { lock (_commands) return [.. _commands]; } }

        public void OnNext(DiagnosticListener listener)
        {
            if (listener.Name == DbLoggerCategory.Name) lock (_subscriptions) _subscriptions.Add(listener.Subscribe(this));
        }

        public void OnNext(KeyValuePair<string, object?> e)
        {
            if (e.Key == RelationalEventId.CommandExecuting.Name && e.Value is CommandEventData { Command.Connection: NpgsqlConnection c } data
                && c.Host == _db.Host && c.Port == _db.Port && c.Database == _db.Database)
                lock (_commands) _commands.Add(data.Command.CommandText);
        }

        public void OnCompleted() { }
        public void OnError(Exception error) { }
        public void Dispose() { lock (_subscriptions) _subscriptions.ForEach(s => s.Dispose()); }
    }
}
