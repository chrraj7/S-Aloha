using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;

namespace Tafarina.Api.Core.Auth;

/// <summary>
/// Proxies dont X-Forwarded-Proto (cookie de session Secure) et X-Forwarded-For (refus d'enrôlement des
/// agents, comptés par adresse) sont crus : le bouclage, puis
/// <c>ForwardedHeaders:KnownProxies</c> (adresses) et <c>ForwardedHeaders:KnownNetworks</c> (CIDR).
/// Un proxy HTTPS oublié ne casse rien de visible : il se lit dans Administration › Santé et au journal.
/// </summary>
public static class TrustedProxies
{
    private const string Proxies = "ForwardedHeaders:KnownProxies", Networks = "ForwardedHeaders:KnownNetworks";

    private static IEnumerable<string> Values(IConfiguration config, string key) =>
        (config.GetSection(key).Get<string[]>() ?? []).Select(v => v.Trim()).Where(v => v.Length > 0);

    public static void Configure(ForwardedHeadersOptions options, IConfiguration config)
    {
        // Une seule étape est lue, la dernière : ce que le client écrit lui-même dans l'en-tête n'est jamais cru.
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        foreach (var value in Values(config, Proxies))
            if (IPAddress.TryParse(value, out var ip)) options.KnownProxies.Add(ip);
        foreach (var value in Values(config, Networks))
            if (System.Net.IPNetwork.TryParse(value, out var cidr)) options.KnownIPNetworks.Add(cidr);
    }

    /// <summary>Valeurs illisibles, donc sans effet : à dire au démarrage.</summary>
    public static List<string> Unreadable(IConfiguration config) =>
        [.. Values(config, Proxies).Where(v => !IPAddress.TryParse(v, out _)),
         .. Values(config, Networks).Where(v => !System.Net.IPNetwork.TryParse(v, out _))];

    /// <summary>Adresse du proxy qui annonce HTTPS sans être déclaré ; null si tout va bien (à lire après UseForwardedHeaders).</summary>
    public static string? Undeclared(HttpContext ctx) =>
        !ctx.Request.IsHttps && ctx.Request.Headers["X-Forwarded-Proto"].ToString().Contains("https", StringComparison.OrdinalIgnoreCase)
            ? ctx.Connection.RemoteIpAddress is { } ip ? (ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip).ToString() : "inconnue"
            : null;

    /// <summary>Un avertissement au journal, une seule fois par démarrage.</summary>
    public static Func<HttpContext, Func<Task>, Task> Warn(ILogger logger)
    {
        var said = 0;
        return (ctx, next) =>
        {
            if (Volatile.Read(ref said) == 0 && Undeclared(ctx) is { } address && Interlocked.Exchange(ref said, 1) == 0)
                logger.LogWarning("Le proxy {Address} annonce HTTPS sans être déclaré : le cookie de session est posé sans Secure. "
                    + "Déclarer son adresse (ForwardedHeaders:KnownProxies) ou son réseau (ForwardedHeaders:KnownNetworks).", address);
            return next();
        };
    }
}
