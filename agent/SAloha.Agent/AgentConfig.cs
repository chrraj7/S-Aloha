using System.Text.Json;
using System.Text.Json.Nodes;

namespace SAloha.Agent;

/// <summary>
/// Agent configuration (CFG-63), written at installation: S-Aloha address (HTTPS
/// only), enrolment token (cleared from the file as soon as enrolment succeeds) and, if needed,
/// the organisation's certificate authority.
/// </summary>
public sealed record AgentConfig(Uri Server, string? EnrollmentToken, string? CaFile)
{
    /// <summary>Default locations; <c>SALOHA_AGENT_CONFIG</c> or <c>--config</c> replace them.</summary>
    public static string DefaultPath => OperatingSystem.IsWindows()
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "S-Aloha", "Agent", "agent.json")
        : "/etc/saloha-agent/agent.json";

    /// <summary>Reads and validates the file; an <c>http://</c> address is refused.</summary>
    public static AgentConfig Load(string path)
    {
        if (!File.Exists(path)) throw new AgentConfigException($"Configuration missing: {path}.");
        JsonObject json;
        try { json = JsonNode.Parse(File.ReadAllText(path)) as JsonObject ?? throw new JsonException(); }
        catch (JsonException) { throw new AgentConfigException($"Configuration unreadable (JSON expected): {path}."); }
        return Parse((string?)json["server"], (string?)json["enrollmentToken"], (string?)json["caFile"]);
    }

    public static AgentConfig Parse(string? server, string? token, string? caFile)
    {
        server = server?.Trim();
        if (string.IsNullOrEmpty(server)) throw new AgentConfigException("S-Aloha address missing (“server”).");
        if (!Uri.TryCreate(server, UriKind.Absolute, out var uri)) throw new AgentConfigException($"Invalid S-Aloha address: {server}.");
        if (uri.Scheme != Uri.UriSchemeHttps)
            throw new AgentConfigException("The agent only talks HTTPS: an http:// address is refused.");
        token = string.IsNullOrWhiteSpace(token) ? null : token.Trim();
        caFile = string.IsNullOrWhiteSpace(caFile) ? null : caFile.Trim();
        return new AgentConfig(new Uri(uri.GetLeftPart(UriPartial.Path).TrimEnd('/') + "/"), token, caFile);
    }

    /// <summary>Removes the enrolment token from the file, without touching the rest (CFG-63).</summary>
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
