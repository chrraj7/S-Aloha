using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Security;
using System.Runtime.InteropServices;
using System.Text;
using Tafarina.Api.Modules.ServiceConfigurationManagement;
using Tafarina.Api.Modules.ServiceConfigurationManagement.Discovery;
using Xunit.Abstractions;

namespace Tafarina.Api.Tests;

/// <summary>
/// Validation temporaire du collecteur WinRM (CFG-57) contre un vrai service WinRM Windows Server.
/// Ignorée hors exécution dédiée (variable d'environnement WINRM_LIVE_HOST absente).
/// </summary>
public class WinRmLiveWindowsTests(ITestOutputHelper output)
{
    private void Log(string line)
    {
        output.WriteLine(line);
        Console.WriteLine(line);
    }

    [Fact]
    public async Task CFG_57_validation_WinRM_reel()
    {
        var host = Environment.GetEnvironmentVariable("WINRM_LIVE_HOST");
        if (string.IsNullOrWhiteSpace(host)) return;

        var port = int.TryParse(Environment.GetEnvironmentVariable("WINRM_LIVE_PORT"), out var p) ? p : WinRmCollector.DefaultPort;
        var user = Environment.GetEnvironmentVariable("WINRM_LIVE_USER") ?? throw new InvalidOperationException("WINRM_LIVE_USER absent.");
        var pass = Environment.GetEnvironmentVariable("WINRM_LIVE_PASS") ?? throw new InvalidOperationException("WINRM_LIVE_PASS absent.");
        var domain = Environment.GetEnvironmentVariable("WINRM_LIVE_DOMAIN") ?? "";
        var label = Environment.GetEnvironmentVariable("WINRM_LIVE_LABEL") ?? "run";

        AppContext.TryGetSwitch("System.Net.Security.UseManagedNtlm", out var useManagedNtlm);
        Log($"=== WINRM LIVE [{label}] ===");
        Log($"Runtime: {RuntimeInformation.FrameworkDescription} | OS: {RuntimeInformation.OSDescription} | UseManagedNtlm={useManagedNtlm}");
        Log($"Cible: https://{host}:{port}/wsman | Compte: {(string.IsNullOrEmpty(domain) ? user : $"{domain}\\{user}")}");

        var uri = new Uri($"https://{host}:{port}/");
        var ct = CancellationToken.None;

        // 1. Sonde HTTP non authentifiée : observer le vrai code et les en-têtes WWW-Authenticate de WinRM.
        using (var rawHandler = new SocketsHttpHandler
        {
            SslOptions = new SslClientAuthenticationOptions { RemoteCertificateValidationCallback = (_, _, _, _) => true }
        })
        using (var rawClient = new HttpClient(rawHandler) { BaseAddress = uri, Timeout = TimeSpan.FromSeconds(15) })
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, "wsman")
            {
                Content = new StringContent("<empty/>", Encoding.UTF8, MediaTypeHeaderValue.Parse("application/soap+xml;charset=UTF-8"))
            };
            using var resp = await rawClient.SendAsync(req, ct);
            var wwwAuth = resp.Headers.WwwAuthenticate.Select(h => h.ToString()).ToList();
            Log($"[Sonde 401] Status={(int)resp.StatusCode} {resp.StatusCode} | WWW-Authenticate=[{string.Join(", ", wwwAuth)}]");
        }

        var network = new NetworkCredential(user, pass, domain);

        // 2. Chemin exact de production : CredentialCache avec "NTLM" seul (WinRmCollector.CollectAsync).
        var ntlmFullOk = await TryReadFullAsync("NTLM (chemin production)", uri, host, port, "NTLM", network, ct);

        // 3. Comparaison avec "Negotiate" pour observer le comportement face à WWW-Authenticate: Negotiate.
        var negotiateFullOk = await TryReadFullAsync("Negotiate (comparaison)", uri, host, port, "Negotiate", network, ct);

        // 4. Sonde classe par classe : tester l'authentification sur Win32_OperatingSystem puis sonder les 7 classes.
        var ntlmAuthOk = ntlmFullOk || await CanReadOsAsync("NTLM", uri, network, ct);
        var negotiateAuthOk = negotiateFullOk || await CanReadOsAsync("Negotiate", uri, network, ct);
        var scheme = ntlmAuthOk ? "NTLM" : negotiateAuthOk ? "Negotiate" : null;
        Log($"[Bilan auth] NTLM(ReadAsync={ntlmFullOk}, OS={ntlmAuthOk}) | Negotiate(ReadAsync={negotiateFullOk}, OS={negotiateAuthOk}) | retenu={scheme ?? "aucun"}");

        if (scheme is not null)
        {
            await ProbeAllClassesAsync(scheme, uri, host, port, network, ct);
            await VerifyTofuAsync(scheme, uri, host, port, network, ct);
            await VerifyWrongPasswordAsync(scheme, uri, host, port, user, domain, ct);
        }
        else
        {
            Log("[Sonde classes] Aucun schéma (NTLM ni Negotiate) n'a pu lire Win32_OperatingSystem.");
        }

        Log($"=== FIN WINRM LIVE [{label}] ===");
    }

    private async Task<bool> CanReadOsAsync(string scheme, Uri uri, NetworkCredential network, CancellationToken ct)
    {
        var known = new ConcurrentDictionary<string, SshHostKey>();
        var cache = new CredentialCache { { uri, scheme, network } };
        using var http = HypervisorApi.ForHost(uri, 1, known, cache);
        var items = await ProbeClassAsync(new WsManClient(http), WsManClient.Cimv2 + "Win32_OperatingSystem", 1, ct);
        return items.Count > 0;
    }

    private async Task<bool> TryReadFullAsync(string title, Uri uri, string host, int port, string scheme, NetworkCredential network, CancellationToken ct)
    {
        var known = new ConcurrentDictionary<string, SshHostKey>();
        var cache = new CredentialCache { { uri, scheme, network } };
        using var http = HypervisorApi.ForHost(uri, 1, known, cache);
        var sw = Stopwatch.StartNew();
        try
        {
            var obs = await WinRmCollector.ReadAsync(new WsManClient(http), host, port, ct);
            sw.Stop();
            if (obs is null)
            {
                Log($"[{title}] ReadAsync -> null en {sw.ElapsedMilliseconds} ms (Win32_OperatingSystem vide ou introuvable).");
                return false;
            }
            Log($"[{title}] SUCCES en {sw.ElapsedMilliseconds} ms (TOFU keys={known.Count})");
            DumpObservation(title, obs);
            return true;
        }
        catch (Exception ex)
        {
            sw.Stop();
            Log($"[{title}] ECHEC en {sw.ElapsedMilliseconds} ms : {ex.GetType().Name}: {ex.Message}");
            if (ex.InnerException is not null)
                Log($"[{title}]   Inner: {ex.InnerException.GetType().Name}: {ex.InnerException.Message}");
            return false;
        }
    }

    private async Task ProbeAllClassesAsync(string scheme, Uri uri, string host, int port, NetworkCredential network, CancellationToken ct)
    {
        Log($"--- Sonde par classe ({scheme}) ---");
        var known = new ConcurrentDictionary<string, SshHostKey>();
        var cache = new CredentialCache { { uri, scheme, network } };
        using var http = HypervisorApi.ForHost(uri, 1, known, cache);
        var wsman = new WsManClient(http);

        var os = await ProbeClassAsync(wsman, WsManClient.Cimv2 + "Win32_OperatingSystem", 10, ct);
        var system = await ProbeClassAsync(wsman, WsManClient.Cimv2 + "Win32_ComputerSystem", 10, ct);
        var bios = await ProbeClassAsync(wsman, WsManClient.Cimv2 + "Win32_BIOS", 10, ct);
        var adapters = await ProbeClassAsync(wsman, WsManClient.Cimv2 + "Win32_NetworkAdapterConfiguration", 64, ct);
        var programs = await ProbeClassAsync(wsman, WsManClient.Cimv2 + "Win32_InstalledWin32Program", SshCollector.MaxSoftware, ct);
        var services = await ProbeClassAsync(wsman, WsManClient.Cimv2 + "Win32_Service", 1000, ct);
        var tcp = await ProbeClassAsync(wsman, WsManClient.StandardCimv2 + "MSFT_NetTCPConnection", 5000, ct);

        if (os.Count > 0)
        {
            Log("  [OS champs] " + FormatDict(os[0], ["Caption", "Version", "BuildNumber", "CSName", "ProductType", "OSArchitecture"]));
        }
        if (system.Count > 0)
        {
            Log("  [ComputerSystem champs] " + FormatDict(system[0], ["DNSHostName", "Domain", "PartOfDomain", "Manufacturer", "Model"]));
        }
        if (bios.Count > 0)
        {
            Log("  [BIOS champs] " + FormatDict(bios[0], ["SerialNumber", "Manufacturer", "SMBIOSBIOSVersion"]));
        }
        Log($"  [Adapters] total={adapters.Count}, IPEnabled=true: {adapters.Count(a => a.TryGetValue("IPEnabled", out var v) && v.Contains("true", StringComparer.OrdinalIgnoreCase))}");
        foreach (var a in adapters.Where(a => a.TryGetValue("IPEnabled", out var v) && v.Contains("true", StringComparer.OrdinalIgnoreCase)).Take(4))
        {
            Log("    adapter: " + FormatDict(a, ["IPEnabled", "MACAddress", "IPAddress", "Description"]));
        }
        Log($"  [Programs] total={programs.Count}, exemples: " + string.Join(" | ", programs.Take(5).Select(p => $"{First(p, "Name")} ({First(p, "Version")})")));
        var running = services.Count(s => First(s, "State") == "Running");
        Log($"  [Services] total={services.Count}, Running={running}, exemples: " + string.Join(", ", services.Where(s => First(s, "State") == "Running").Take(8).Select(s => First(s, "Name"))));
        var listen = tcp.Count(c => First(c, "State") == "2");
        var established = tcp.Count(c => First(c, "State") == "5");
        Log($"  [TCP] total={tcp.Count}, Listen(2)={listen}, Established(5)={established}");

        if (os.Count > 0)
        {
            var obs = WinRmCollector.Build(host, port, os[0], system.FirstOrDefault() ?? [], bios.FirstOrDefault() ?? [], adapters, programs, services, tcp);
            DumpObservation($"Build({scheme})", obs);
        }
    }

    private async Task<List<Dictionary<string, List<string>>>> ProbeClassAsync(WsManClient wsman, string resourceUri, int max, CancellationToken ct)
    {
        var shortName = resourceUri[(resourceUri.LastIndexOf("/wmi/", StringComparison.Ordinal) + 5)..];
        var sw = Stopwatch.StartNew();
        try
        {
            var items = await wsman.EnumerateAsync(resourceUri, ct, max);
            sw.Stop();
            Log($"  [Classe] {shortName} -> {items.Count} instance(s) en {sw.ElapsedMilliseconds} ms");
            return items;
        }
        catch (Exception ex)
        {
            sw.Stop();
            Log($"  [Classe] {shortName} -> ERREUR en {sw.ElapsedMilliseconds} ms : {ex.GetType().Name}: {ex.Message}");
            return [];
        }
    }

    private async Task VerifyTofuAsync(string scheme, Uri uri, string host, int port, NetworkCredential network, CancellationToken ct)
    {
        var known = new ConcurrentDictionary<string, SshHostKey>();
        var cache = new CredentialCache { { uri, scheme, network } };
        using (var http1 = HypervisorApi.ForHost(uri, 1, known, cache))
        {
            var os1 = await new WsManClient(http1).EnumerateAsync(WsManClient.Cimv2 + "Win32_OperatingSystem", ct, 1);
            Log($"[TOFU 1er contact] os={os1.Count}, known={known.Count}, algo={known.Values.FirstOrDefault()?.Algorithm}, fp_len={known.Values.FirstOrDefault()?.Fingerprint.Length}");
        }
        using (var http2 = HypervisorApi.ForHost(uri, 1, known, cache))
        {
            var os2 = await new WsManClient(http2).EnumerateAsync(WsManClient.Cimv2 + "Win32_OperatingSystem", ct, 1);
            Log($"[TOFU 2e contact] os={os2.Count}, refused={http2.CertificateRefused}");
        }
        if (known.TryGetValue(host, out var key))
        {
            key.Fingerprint = "empreinte-differente-test";
            using var http3 = HypervisorApi.ForHost(uri, 1, known, cache);
            try
            {
                await new WsManClient(http3).EnumerateAsync(WsManClient.Cimv2 + "Win32_OperatingSystem", ct, 1);
                Log("[TOFU certificat modifié] ANOMALIE : connexion acceptée malgré empreinte modifiée.");
            }
            catch (Exception ex)
            {
                Log($"[TOFU certificat modifié] REFUS OK (CertificateRefused={http3.CertificateRefused}) : {ex.GetType().Name}: {ex.Message}");
            }
        }
    }

    private async Task VerifyWrongPasswordAsync(string scheme, Uri uri, string host, int port, string user, string domain, CancellationToken ct)
    {
        const string badSecret = "MauvaisMotDePasseSecretTest99!";
        var known = new ConcurrentDictionary<string, SshHostKey>();
        var cache = new CredentialCache { { uri, scheme, new NetworkCredential(user, badSecret, domain) } };
        using var http = HypervisorApi.ForHost(uri, 1, known, cache);
        try
        {
            await WinRmCollector.ReadAsync(new WsManClient(http), host, port, ct);
            Log("[Mauvais mot de passe] ANOMALIE : accès accepté.");
        }
        catch (Exception ex)
        {
            var leaked = ex.ToString().Contains(badSecret, StringComparison.Ordinal);
            Log($"[Mauvais mot de passe] REFUS OK : {ex.GetType().Name}: {ex.Message} | fuite_secret={leaked}");
        }
    }

    private void DumpObservation(string prefix, Observation obs)
    {
        var svcLines = obs.Services?.Split('\n', StringSplitOptions.RemoveEmptyEntries) ?? [];
        Log($"  [{prefix} Observation] Type={obs.Type} | Hostname={obs.Hostname} | OS={obs.Os}");
        Log($"  [{prefix} Matériel] Vendor={obs.Vendor} | Model={obs.Model} | Serial={obs.SerialNumber} | MAC={obs.MacAddress}");
        Log($"  [{prefix} Logiciels] count={obs.Software?.Count ?? 0} | top5=[{string.Join("; ", (obs.Software ?? []).Take(5).Select(s => $"{s.Name} {s.Version}"))}]");
        Log($"  [{prefix} Services] count={svcLines.Length} | top8=[{string.Join(", ", svcLines.Take(8))}]");
        Log($"  [{prefix} Réseau] ListeningPorts={obs.ListeningPorts ?? "(aucun)"} | Flows={obs.Flows?.Count ?? 0}");
        if (obs.Flows is { Count: > 0 })
            Log($"  [{prefix} Flux ex.] {string.Join(", ", obs.Flows.Take(8).Select(f => $"{(f.Outbound ? "OUT" : "IN")}:{f.PeerIp}:{f.Port}"))}");
    }

    private static string? First(Dictionary<string, List<string>> d, string key) =>
        d.TryGetValue(key, out var list) && list.Count > 0 ? list[0] : null;

    private static string FormatDict(Dictionary<string, List<string>> d, string[] keys) =>
        string.Join(" | ", keys.Select(k => $"{k}={(d.TryGetValue(k, out var v) ? string.Join(",", v) : "<absent>")}"));
}
