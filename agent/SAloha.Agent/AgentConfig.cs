using System.Text.Json;
using System.Text.Json.Nodes;

namespace SAloha.Agent;

/// <summary>
/// Configuration de l'agent (CFG-63), écrite à l'installation : adresse de S-Aloha (HTTPS
/// seulement), jeton d'enrôlement (effacé du fichier dès l'enrôlement réussi) et, au besoin,
/// l'autorité de certification de l'organisation.
/// </summary>
public sealed record AgentConfig(Uri Server, string? EnrollmentToken, string? CaFile)
{
    /// <summary>Emplacements par défaut ; <c>SALOHA_AGENT_CONFIG</c> ou <c>--config</c> les remplacent.</summary>
    public static string DefaultPath => OperatingSystem.IsWindows()
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "S-Aloha", "Agent", "agent.json")
        : "/etc/saloha-agent/agent.json";

    /// <summary>Lit et valide le fichier ; une adresse <c>http://</c> est refusée.</summary>
    public static AgentConfig Load(string path)
    {
        if (!File.Exists(path)) throw new AgentConfigException($"Configuration absente : {path}.");
        JsonObject json;
        try { json = JsonNode.Parse(File.ReadAllText(path)) as JsonObject ?? throw new JsonException(); }
        catch (JsonException) { throw new AgentConfigException($"Configuration illisible (JSON attendu) : {path}."); }
        return Parse((string?)json["server"], (string?)json["enrollmentToken"], (string?)json["caFile"]);
    }

    public static AgentConfig Parse(string? server, string? token, string? caFile)
    {
        server = server?.Trim();
        if (string.IsNullOrEmpty(server)) throw new AgentConfigException("Adresse de S-Aloha absente (« server »).");
        if (!Uri.TryCreate(server, UriKind.Absolute, out var uri)) throw new AgentConfigException($"Adresse de S-Aloha invalide : {server}.");
        if (uri.Scheme != Uri.UriSchemeHttps)
            throw new AgentConfigException("L'agent ne parle qu'en HTTPS : une adresse http:// est refusée.");
        token = string.IsNullOrWhiteSpace(token) ? null : token.Trim();
        caFile = string.IsNullOrWhiteSpace(caFile) ? null : caFile.Trim();
        return new AgentConfig(new Uri(uri.GetLeftPart(UriPartial.Path).TrimEnd('/') + "/"), token, caFile);
    }

    /// <summary>Retire le jeton d'enrôlement du fichier, sans toucher au reste (CFG-63).</summary>
    public static void EraseToken(string path)
    {
        var json = JsonNode.Parse(File.ReadAllText(path)) as JsonObject ?? new JsonObject();
        if (!json.Remove("enrollmentToken")) return;
        var temp = path + ".tmp";
        File.WriteAllText(temp, json.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(temp, File.GetUnixFileMode(path));
        File.Move(temp, path, overwrite: true);
    }
}

public sealed class AgentConfigException(string message) : Exception(message);
