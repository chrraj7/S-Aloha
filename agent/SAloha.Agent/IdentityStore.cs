using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace SAloha.Agent;

/// <summary>Identité d'agent rendue par l'enrôlement (CFG-59) : ne sert qu'à déposer des rapports.</summary>
public sealed record AgentIdentity(int AgentId, string Secret)
{
    /// <summary>En-tête <c>Authorization: Agent &lt;id&gt;.&lt;secret&gt;</c>.</summary>
    public string Header => $"{AgentId}.{Secret}";

    /// <summary>Jamais le secret dans un journal (CFG-63).</summary>
    public override string ToString() => $"agent {AgentId}";
}

/// <summary>
/// Garde l'identité de l'agent (CFG-63) : sous Windows, chiffrée par DPAPI à la portée de la
/// machine ; sous Linux, dans un fichier lisible du seul compte de l'agent (0600).
/// </summary>
public sealed class IdentityStore(string path)
{
    private static readonly byte[] Entropy = "S-Aloha agent d'inventaire"u8.ToArray();

    public static string DefaultPath => OperatingSystem.IsWindows()
        ? System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "S-Aloha", "Agent", "identity.dat")
        : "/var/lib/saloha-agent/identity.json";

    public string FilePath => path;

    public AgentIdentity? Load()
    {
        if (!File.Exists(path)) return null;
        try
        {
            var bytes = File.ReadAllBytes(path);
            if (OperatingSystem.IsWindows()) bytes = Unprotect(bytes);
            return JsonSerializer.Deserialize<AgentIdentity>(bytes, JsonSerializerOptions.Web) is { AgentId: > 0, Secret.Length: > 0 } id ? id : null;
        }
        catch (Exception ex) when (ex is JsonException or CryptographicException) { return null; }
    }

    public void Save(AgentIdentity identity)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(identity, JsonSerializerOptions.Web);
        var temp = path + ".tmp";
        if (OperatingSystem.IsWindows())
        {
            File.WriteAllBytes(temp, Protect(bytes));
        }
        else
        {
            // Créé d'emblée en 0600 : le secret n'est jamais lisible d'un autre compte, même un instant.
            using var stream = new FileStream(temp, new FileStreamOptions
            {
                Mode = FileMode.Create, Access = FileAccess.Write, UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite,
            });
            stream.Write(bytes);
        }
        File.Move(temp, path, overwrite: true);
    }

    public void Delete()
    {
        if (File.Exists(path)) File.Delete(path);
    }

    [SupportedOSPlatform("windows")]
    private static byte[] Protect(byte[] data) => ProtectedData.Protect(data, Entropy, DataProtectionScope.LocalMachine);

    [SupportedOSPlatform("windows")]
    private static byte[] Unprotect(byte[] data) => ProtectedData.Unprotect(data, Entropy, DataProtectionScope.LocalMachine);
}
