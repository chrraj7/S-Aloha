using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace Tafarina.Features.LanguageModel;

/// <summary>
/// OPT-24 : avant tout envoi au modèle, les adresses IP et MAC, les noms d'hôte et FQDN, les numéros de série, les
/// comptes et les adresses de courriel sont remplacés par des jetons stables le temps d'une requête (<c>IP_1</c>,
/// <c>HOTE_3</c>, <c>COMPTE_2</c>), puis rétablis dans la réponse. Les valeurs que l'appelant connaît (nom d'un CI,
/// numéro de série) se déclarent en plus des motifs reconnus. La règle vaut dans le SI comme hors du SI.
/// </summary>
public sealed partial class Pseudonymizer
{
    public const string Ip = "IP", Mac = "MAC", Host = "HOTE", Serial = "SERIE", Account = "COMPTE", Mail = "COURRIEL";

    private readonly Dictionary<string, string> tokenOf = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> valueOf = [];
    private readonly Dictionary<string, int> counters = [];
    private readonly List<(string Kind, string Value)> declared = [];
    private readonly HashSet<string> held = [];

    /// <summary>Jetons de cette requête et leur valeur, pour rétablir la réponse et reconnaître un jeton inventé.</summary>
    public IReadOnlyDictionary<string, string> Tokens => valueOf;

    /// <summary>
    /// Valeur connue de l'appelant, remplacée partout où elle paraît entière (la plus longue d'abord), jamais à l'intérieur
    /// d'un mot : un compte <c>admin</c> laisse « administrateur » intact, une adresse <c>10.1.2.3</c> laisse <c>10.1.2.34</c>
    /// au motif des adresses IP. Les courriels sont remplacés avant, en entier.
    /// </summary>
    public Pseudonymizer Declare(string kind, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value) && value.Trim().Length >= 3) declared.Add((kind, value.Trim()));
        return this;
    }

    private string TokenFor(string kind, string value)
    {
        if (tokenOf.TryGetValue(value, out var token)) return token;
        counters[kind] = counters.GetValueOrDefault(kind) + 1;
        token = $"{kind}_{counters[kind]}";
        tokenOf[value] = token;
        valueOf[token] = value;
        return token;
    }

    // Courriels d'abord (ils contiennent un domaine et parfois un compte déclaré), puis valeurs déclarées, serveur d'un
    // chemin réseau \\serveur\partage, comptes DOMAINE\nom, MAC, IP, FQDN.
    [GeneratedRegex(@"\b[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}\b")] private static partial Regex Mails();
    // Le serveur d'un chemin UNC, nom court ou FQDN (une adresse IP reste au motif des IP) : un jeton d'hôte, rétabli.
    [GeneratedRegex(@"(?<=(?<![\w\\])\\\\)(?=[A-Za-z0-9.-]*[A-Za-z])[A-Za-z0-9](?:[A-Za-z0-9.-]{0,251}[A-Za-z0-9])?(?=\\)")]
    private static partial Regex UncHosts();
    // Un compte DOMAINE\nom, mais pas un segment de chemin UNC (\\serveur\partage\dossier) : sans cette réserve,
    // « srv-fic-01\paie » devenait un compte, rendu « l'utilisateur » dans un brouillon d'article (RED-08).
    [GeneratedRegex(@"(?<!\\\\[^\s\\]+\\(?:[^\s\\]+\\)*)(?<!\\\\)\b[A-Za-z][A-Za-z0-9-]{1,14}\\[A-Za-z0-9._-]{2,}\b")]
    private static partial Regex Accounts();
    [GeneratedRegex(@"\b(?:[0-9A-Fa-f]{2}[:-]){5}[0-9A-Fa-f]{2}\b")] private static partial Regex Macs();
    [GeneratedRegex(@"\b(?:(?:25[0-5]|2[0-4]\d|1?\d?\d)\.){3}(?:25[0-5]|2[0-4]\d|1?\d?\d)\b")] private static partial Regex Ipv4();
    // IPv6, formes compressées comprises (fe80::1) : repérage large, puis validée par IPAddress.
    [GeneratedRegex(@"(?<![\w:])[0-9A-Fa-f]{0,4}(?::[0-9A-Fa-f]{0,4}){2,7}(?![\w:])")] private static partial Regex Ipv6();
    [GeneratedRegex(@"\b(?=[A-Za-z0-9-]*[A-Za-z])(?:[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?\.)+(?:local|lan|intra|corp|internal|[A-Za-z]{2,6})\b")]
    private static partial Regex Fqdns();
    [GeneratedRegex(@"\b(?:IP|MAC|HOTE|SERIE|COMPTE|COURRIEL)_\d+\b")] private static partial Regex TokenPattern();
    // Un nom en deux parties, « prenom.nom » : ni partie d'un courriel, ni d'un nom à trois parties ou plus.
    [GeneratedRegex(@"(?<![\w.@\\-])[A-Za-z][A-Za-z0-9-]{0,40}\.[A-Za-z][A-Za-z0-9-]{0,40}(?![\w@\\-]|\.[A-Za-z0-9])")]
    private static partial Regex TwoPartNames();

    /// <summary>
    /// RED-08 : les noms de forme <c>prenom.nom</c> d'un texte, <paramref name="max"/> au plus, dans l'ordre où ils
    /// paraissent. Le motif des FQDN en prendrait certains pour des noms d'hôte (<c>lova.rabe</c>) ; l'appelant fait vérifier
    /// dans l'annuaire ceux qui sont des comptes, et les déclare comme tels avant <see cref="Apply"/>.
    /// </summary>
    public static IReadOnlyList<string> AccountCandidates(string text, int max) =>
        TwoPartNames().Matches(text ?? "").Select(m => m.Value).Distinct(StringComparer.OrdinalIgnoreCase).Take(max).ToList();

    public string Apply(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        text = Mails().Replace(text, m => TokenFor(Mail, m.Value));
        foreach (var (kind, value) in declared.OrderByDescending(d => d.Value.Length))
            text = Regex.Replace(text, $@"(?<!\w){Regex.Escape(value)}(?!\w)", _ => TokenFor(kind, value), RegexOptions.IgnoreCase);
        text = UncHosts().Replace(text, m => TokenFor(Host, m.Value));
        text = Accounts().Replace(text, m => TokenFor(Account, m.Value));
        text = Macs().Replace(text, m => TokenFor(Mac, m.Value));
        text = Ipv4().Replace(text, m => TokenFor(Ip, m.Value));
        text = Ipv6().Replace(text, m => m.Value.Any(Uri.IsHexDigit) && IPAddress.TryParse(m.Value, out var ip)
            && ip.AddressFamily == AddressFamily.InterNetworkV6 ? TokenFor(Ip, m.Value) : m.Value);
        text = Fqdns().Replace(text, m => TokenPattern().IsMatch(m.Value) ? m.Value : TokenFor(Host, m.Value));
        return text;
    }

    /// <summary>
    /// RED-08 : jetons de ces sortes laissés tels quels au rétablissement (comptes et courriels d'un brouillon d'article,
    /// lu ensuite par toute l'organisation) ; l'appelant les remplace par un mot neutre.
    /// </summary>
    public Pseudonymizer Hold(params string[] kinds)
    {
        held.UnionWith(kinds);
        return this;
    }

    /// <summary>Sorte d'un jeton : <c>HOTE_3</c> → <c>HOTE</c>.</summary>
    public static string KindOf(string token) => token[..token.LastIndexOf('_')];

    /// <summary>Rétablit les valeurs d'origine dans une réponse du modèle, sauf les sortes retenues (<see cref="Hold"/>).</summary>
    public string Restore(string text) =>
        TokenPattern().Replace(text, m => held.Contains(KindOf(m.Value)) ? m.Value : valueOf.GetValueOrDefault(m.Value, m.Value));

    /// <summary>Jetons présents dans un texte (rétabli ou non).</summary>
    public static IEnumerable<string> TokensIn(string text) => TokenPattern().Matches(text).Select(m => m.Value).Distinct();

    /// <summary>OPT-25 : jetons cités par la réponse que cette requête n'a pas émis (inventés par le modèle).</summary>
    public IReadOnlyList<string> UnknownTokens(string text) =>
        TokenPattern().Matches(text).Select(m => m.Value).Where(t => !valueOf.ContainsKey(t)).Distinct().ToList();
}
