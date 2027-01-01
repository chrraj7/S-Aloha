using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Tafarina.Api.Core.Auth;
using Tafarina.Api.Modules.ServiceConfigurationManagement.Discovery;

namespace Tafarina.Api.Tests;

/// <summary>
/// S1 : <c>docker-compose.yml</c> ne porte aucun secret d'exemple (valeurs vides, fournies par
/// l'environnement) ; seul <c>docker-compose.demo.yml</c>, public par construction, les garde,
/// et ce sont bien celles que S7 reconnaît pour les accepter en démonstration.
/// </summary>
public class ComposeSecretsTests
{
    // Valeur de SampleSecrets.SampleDbPassword, privée.
    private const string SampleDbPassword = "ChangeMe_Str0ng!";

    private static string Read(string name)
    {
        // Les tests s'exécutent depuis bin/… : on remonte jusqu'à la racine du dépôt.
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var path = Path.Combine(dir.FullName, name);
            if (File.Exists(path)) return File.ReadAllText(path);
        }
        throw new FileNotFoundException(name);
    }

    [Fact]
    public void Les_images_suivent_le_verrou_npm_et_tournent_sans_privilege()
    {
        var web = Read("frontend/Dockerfile");
        Assert.Contains("COPY package.json package-lock.json ./", web);
        Assert.Contains("RUN npm ci", web);
        Assert.DoesNotContain("npm install", web);
        foreach (var image in new[] { "backend/Dockerfile", "features/Tafarina.Features/Dockerfile", "features/Tafarina.Mcp/Dockerfile" })
            Assert.Contains("USER $APP_UID", Read(image));
        // API, conteneur des fonctionnalités, serveur MCP, Sompitra et interface : lecture seule, aucune capacité.
        var compose = Read("docker-compose.yml");
        Assert.Equal(5, Regex.Count(compose, @"^    read_only: true\r?$", RegexOptions.Multiline));
        Assert.Equal(5, Regex.Count(compose, @"^    cap_drop: \[""ALL""\]\r?$", RegexOptions.Multiline));
    }

    [Fact]
    public void Le_conteneur_de_l_interface_tourne_sans_privilege_et_ecrit_dans_tmp_seulement()
    {
        var compose = Read("docker-compose.yml");
        var web = Regex.Match(compose, @"^  web:\r?\n(?:(?:    .*|)\r?\n)*", RegexOptions.Multiline).Value;
        Assert.Contains("    user: \"101:101\"", web);
        Assert.Contains("    read_only: true", web);
        Assert.Contains("    cap_drop: [\"ALL\"]", web);
        Assert.Contains("    security_opt: [\"no-new-privileges:true\"]", web);
        Assert.Contains("    tmpfs: [\"/tmp\"]", web);
        // Le port 80 reste celui du service : Caddy (https/Caddyfile) et les proxys amont n'ont rien à changer.
        Assert.Contains("      net.ipv4.ip_unprivileged_port_start: \"0\"", web);
        Assert.Contains("      - \"80:80\"", web);
        // Fichier du processus et fichiers temporaires de nginx : dans /tmp, seul répertoire inscriptible.
        Assert.Contains("pid /tmp/nginx.pid;", Read("frontend/Dockerfile"));
        var nginx = Read("frontend/nginx.conf");
        foreach (var temp in new[] { "client_body", "proxy", "fastcgi", "uwsgi", "scgi" })
            Assert.Contains($"{temp}_temp_path /tmp/{temp}_temp;", nginx);
    }

    [Fact]
    public void S1_docker_compose_ne_porte_aucun_secret_d_exemple()
    {
        var compose = Read("docker-compose.yml");
        Assert.DoesNotContain(SampleSecrets.SampleJwtKey, compose);
        Assert.DoesNotContain(SampleSecrets.SampleVaultKey, compose);
        Assert.DoesNotContain(SampleDbPassword, compose);
        Assert.Contains("${POSTGRES_PASSWORD:-}", compose);
        Assert.Contains("${JWT_KEY:-}", compose);
        Assert.Contains("${DISCOVERY_VAULT_KEY:-}", compose);
    }

    [Fact]
    public void S1_le_mot_de_passe_du_compte_de_service_vient_de_l_environnement_et_vide_il_est_refuse()
    {
        var compose = Read("docker-compose.yml");
        Assert.DoesNotContain("MotDePasseServiceAccount", compose);
        Assert.Contains("Ldap__BindPassword: \"${LDAP_BIND_PASSWORD:-}\"", compose);
        // La démonstration garde son compte de service, celui de l'annuaire qu'elle démarre.
        Assert.Contains("Ldap__BindPassword: \"Demo-Service-2026\"", Read("docker-compose.demo.yml"));
        // Ce que donne docker-compose.yml sans LDAP_BIND_PASSWORD : une valeur vide, qui l'emporte sur celle
        // d'appsettings.json ; un bind sans mot de passe serait anonyme, l'API refuse de démarrer (S7).
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = new string('x', 64), ["Ldap:BindPassword"] = "", ["ConnectionStrings:Default"] = "Host=db;Password=autre"
        }).Build();
        Assert.Contains("Ldap:BindPassword est vide", Assert.Single(SampleSecrets.Problems(config)));
    }

    [Fact]
    public void S1_la_demonstration_garde_les_valeurs_d_exemple_reconnues_par_S7()
    {
        var demo = Read("docker-compose.demo.yml");
        Assert.Contains(SampleSecrets.SampleJwtKey, demo);
        Assert.Contains(SampleSecrets.SampleVaultKey, demo);
        Assert.Contains(SampleDbPassword, demo);
        Assert.Contains("Security__AllowSampleSecrets: \"true\"", demo);
    }

    [Fact]
    public void OPT_10_le_jeton_d_exemple_du_conteneur_ne_vit_que_dans_la_demonstration_et_S7_le_refuse()
    {
        var compose = Read("docker-compose.yml");
        Assert.DoesNotContain(SampleSecrets.SampleFeaturesToken, compose);
        Assert.Contains("Features__Token: \"${FEATURES_TOKEN:-}\"", compose);
        Assert.Contains("profiles: [\"fonctionnalites\"]", compose);
        // OPT-11 : le port interne de l'API ne se publie jamais.
        Assert.DoesNotContain("8081:", compose);
        // En démonstration, l'API et le conteneur reçoivent le même jeton d'exemple.
        var demo = Read("docker-compose.demo.yml");
        Assert.Equal(2, Regex.Matches(demo, Regex.Escape($"Features__Token: \"{SampleSecrets.SampleFeaturesToken}\"")).Count);
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = new string('x', 64), ["Ldap:BindPassword"] = "vrai-secret", ["ConnectionStrings:Default"] = "Host=db;Password=autre",
            ["Features:Token"] = SampleSecrets.SampleFeaturesToken
        }).Build();
        Assert.Contains("Features:Token", Assert.Single(SampleSecrets.Problems(config)));
    }

    [Fact]
    public void S1_un_coffre_laisse_vide_par_le_compose_n_empeche_pas_le_demarrage_mais_refuse_d_enregistrer()
    {
        // Ce que donne docker-compose.yml sans DISCOVERY_VAULT_KEY : une valeur vide, qui
        // l'emporte sur celle d'appsettings.json.
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = new string('x', 64), ["Ldap:BindPassword"] = "vrai-secret", ["ConnectionStrings:Default"] = "Host=db;Password=autre",
            ["Discovery:VaultKey"] = ""
        }).Build();
        Assert.Empty(SampleSecrets.Problems(config));
        var vault = new CredentialVault(config);
        Assert.False(vault.Configured);
        Assert.Throws<InvalidOperationException>(() => vault.Protect("secret"));
    }
}
