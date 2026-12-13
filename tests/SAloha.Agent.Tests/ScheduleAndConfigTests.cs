using System.Text.Json.Nodes;
using SAloha.Agent;

namespace SAloha.Agent.Tests;

/// <summary>CFG-61 (rythme d'envoi) et CFG-63 (configuration : HTTPS seulement, jeton effacé après l'enrôlement).</summary>
public class ScheduleAndConfigTests
{
    [Fact]
    public void CFG_61_intervalle_de_l_api_a_dix_pour_cent_pres()
    {
        var schedule = new Schedule(new Random(25));
        var delays = Enumerable.Range(0, 500).Select(_ => schedule.AfterSuccess(24)).ToList();
        Assert.All(delays, d => Assert.InRange(d.TotalHours, 24 * 0.9, 24 * 1.1));
        Assert.True(delays.Max() - delays.Min() > TimeSpan.FromHours(3), "l'aléa étale les envois");

        Assert.InRange(schedule.AfterSuccess(6).TotalHours, 5.4, 6.6);
        // Hors de 1 à 168 : la valeur précédente est gardée.
        Assert.InRange(schedule.AfterSuccess(0).TotalHours, 5.4, 6.6);
        Assert.InRange(schedule.AfterSuccess(500).TotalHours, 5.4, 6.6);
        Assert.InRange(schedule.AfterSuccess(null).TotalHours, 5.4, 6.6);
    }

    [Fact]
    public void CFG_61_sans_reseau_delai_croissant_de_5_minutes_a_1_heure()
    {
        var schedule = new Schedule(new Random(1));
        var minutes = Enumerable.Range(0, 7).Select(_ => schedule.AfterFailure().TotalMinutes).ToList();
        Assert.Equal([5, 10, 20, 40, 60, 60, 60], minutes);
        // Un rapport accepté remet le compteur à zéro.
        schedule.AfterSuccess(24);
        Assert.Equal(5, schedule.AfterFailure().TotalMinutes);

        // 429 : le délai de l'API, une minute au moins ; sans délai, comme un échec.
        Assert.Equal(TimeSpan.FromMinutes(1), schedule.AfterTooMany(TimeSpan.FromSeconds(20)));
        Assert.Equal(TimeSpan.FromMinutes(25), schedule.AfterTooMany(TimeSpan.FromMinutes(25)));
        Assert.Equal(TimeSpan.FromMinutes(10), schedule.AfterTooMany(null));
    }

    [Fact]
    public void CFG_63_https_seulement()
    {
        var config = AgentConfig.Parse(" https://saloha.exemple.org/s-aloha ", " sae_jeton ", "");
        Assert.Equal("https://saloha.exemple.org/s-aloha/", config.Server.ToString());
        Assert.Equal("sae_jeton", config.EnrollmentToken);
        Assert.Null(config.CaFile);
        Assert.Equal("https://saloha.exemple.org/", AgentConfig.Parse("https://saloha.exemple.org", null, null).Server.ToString());

        Assert.Contains("HTTPS", Assert.Throws<AgentConfigException>(() => AgentConfig.Parse("http://saloha.exemple.org", "sae_x", null)).Message);
        Assert.Throws<AgentConfigException>(() => AgentConfig.Parse("", "sae_x", null));
        Assert.Throws<AgentConfigException>(() => AgentConfig.Parse("saloha.exemple.org", "sae_x", null));
        Assert.Throws<AgentConfigException>(() => AgentConfig.Parse("ftp://saloha.exemple.org", "sae_x", null));
    }

    [Fact]
    public void CFG_63_le_jeton_est_efface_du_fichier_et_le_reste_garde()
    {
        var dir = Directory.CreateTempSubdirectory("agent-config-");
        try
        {
            var path = Path.Combine(dir.FullName, "agent.json");
            File.WriteAllText(path, """{ "server": "https://saloha.exemple.org", "enrollmentToken": "sae_secret", "caFile": "/etc/saloha-agent/ca.pem" }""");
            if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);

            AgentConfig.EraseToken(path);
            var json = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
            Assert.False(json.ContainsKey("enrollmentToken"));
            Assert.DoesNotContain("sae_secret", File.ReadAllText(path));
            Assert.Equal("https://saloha.exemple.org", (string?)json["server"]);
            Assert.Equal("/etc/saloha-agent/ca.pem", (string?)json["caFile"]);
            if (!OperatingSystem.IsWindows())
                Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(path));

            var config = AgentConfig.Load(path);
            Assert.Null(config.EnrollmentToken);
            AgentConfig.EraseToken(path); // déjà effacé : rien ne change
            Assert.Equal(json.ToJsonString(), JsonNode.Parse(File.ReadAllText(path))!.ToJsonString());
        }
        finally { dir.Delete(true); }
    }

    [Fact]
    public void CFG_63_configuration_absente_ou_illisible()
    {
        Assert.Contains("missing", Assert.Throws<AgentConfigException>(() => AgentConfig.Load("/nulle/part/agent.json")).Message);
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, "pas du JSON");
            Assert.Contains("unreadable", Assert.Throws<AgentConfigException>(() => AgentConfig.Load(path)).Message);
        }
        finally { File.Delete(path); }
    }
}
