using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace SAloha.Agent;

/// <summary>Agent identity returned by enrolment (CFG-59): it only serves to deliver reports.</summary>
public sealed record AgentIdentity(int AgentId, string Secret)
{
    /// <summary>Header <c>Authorization: Agent &lt;id&gt;.&lt;secret&gt;</c>.</summary>
    public string Header => $"{AgentId}.{Secret}";

    /// <summary>Never the secret in a log (CFG-63).</summary>
    public override string ToString() => $"agent {AgentId}";
}

/// <summary>
/// Keeps the agent identity (CFG-63): on Windows, encrypted by DPAPI with machine
/// scope; on Linux, in a file readable by the agent's account only (0600).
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
            // Created as 0600 from the start: the secret is never readable by another account, even for a moment.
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
