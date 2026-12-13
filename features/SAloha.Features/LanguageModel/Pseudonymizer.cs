using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace SAloha.Features.LanguageModel;

/// <summary>
/// OPT-24: before anything is sent to the model, IP and MAC addresses, host names and FQDNs, serial numbers,
/// accounts and email addresses are replaced by tokens that are stable for the time of a request (<c>IP_1</c>,
/// <c>HOST_3</c>, <c>ACCOUNT_2</c>), then restored in the answer. The values the caller knows (name of a CI,
/// serial number) are declared in addition to the recognised patterns. The rule applies inside the information system as outside it.
/// </summary>
public sealed partial class Pseudonymizer
{
    public const string Ip = "IP", Mac = "MAC", Host = "HOST", Serial = "SERIAL", Account = "ACCOUNT", Mail = "EMAIL";

    private readonly Dictionary<string, string> tokenOf = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> valueOf = [];
    private readonly Dictionary<string, int> counters = [];
    private readonly List<(string Kind, string Value)> declared = [];
    private readonly HashSet<string> held = [];

    /// <summary>Tokens of this request and their value, to restore the answer and recognise an invented token.</summary>
    public IReadOnlyDictionary<string, string> Tokens => valueOf;

    /// <summary>
    /// Value known to the caller, replaced wherever it appears whole (the longest first), never inside
    /// a word: an account <c>admin</c> leaves "administrator" intact, an address <c>10.1.2.3</c> leaves <c>10.1.2.34</c>
    /// to the IP address pattern. Emails are replaced before, whole.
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

    // Emails first (they contain a domain and sometimes a declared account), then declared values, DOMAIN\name
    // accounts, MAC, IP, FQDN.
    [GeneratedRegex(@"\b[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}\b")] private static partial Regex Mails();
    [GeneratedRegex(@"\b[A-Za-z][A-Za-z0-9-]{1,14}\\[A-Za-z0-9._-]{2,}\b")] private static partial Regex Accounts();
    [GeneratedRegex(@"\b(?:[0-9A-Fa-f]{2}[:-]){5}[0-9A-Fa-f]{2}\b")] private static partial Regex Macs();
    [GeneratedRegex(@"\b(?:(?:25[0-5]|2[0-4]\d|1?\d?\d)\.){3}(?:25[0-5]|2[0-4]\d|1?\d?\d)\b")] private static partial Regex Ipv4();
    // IPv6, compressed forms included (fe80::1): broad detection, then validated by IPAddress.
    [GeneratedRegex(@"(?<![\w:])[0-9A-Fa-f]{0,4}(?::[0-9A-Fa-f]{0,4}){2,7}(?![\w:])")] private static partial Regex Ipv6();
    [GeneratedRegex(@"\b(?=[A-Za-z0-9-]*[A-Za-z])(?:[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?\.)+(?:local|lan|intra|corp|internal|[A-Za-z]{2,6})\b")]
    private static partial Regex Fqdns();
    [GeneratedRegex(@"\b(?:IP|MAC|HOST|SERIAL|ACCOUNT|EMAIL)_\d+\b")] private static partial Regex TokenPattern();
    // A two-part name, "firstname.lastname": neither part of an email, nor of a name with three parts or more.
    [GeneratedRegex(@"(?<![\w.@\\-])[A-Za-z][A-Za-z0-9-]{0,40}\.[A-Za-z][A-Za-z0-9-]{0,40}(?![\w@\\-]|\.[A-Za-z0-9])")]
    private static partial Regex TwoPartNames();

    /// <summary>
    /// RED-08: the <c>firstname.lastname</c> names of a text, <paramref name="max"/> at most, in the order in which they
    /// appear. The FQDN pattern would take some of them for host names (<c>lova.rabe</c>); the caller has the directory
    /// check which ones are accounts, and declares them as such before <see cref="Apply"/>.
    /// </summary>
    public static IReadOnlyList<string> AccountCandidates(string text, int max) =>
        TwoPartNames().Matches(text ?? "").Select(m => m.Value).Distinct(StringComparer.OrdinalIgnoreCase).Take(max).ToList();

    public string Apply(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        text = Mails().Replace(text, m => TokenFor(Mail, m.Value));
        foreach (var (kind, value) in declared.OrderByDescending(d => d.Value.Length))
            text = Regex.Replace(text, $@"(?<!\w){Regex.Escape(value)}(?!\w)", _ => TokenFor(kind, value), RegexOptions.IgnoreCase);
        text = Accounts().Replace(text, m => TokenFor(Account, m.Value));
        text = Macs().Replace(text, m => TokenFor(Mac, m.Value));
        text = Ipv4().Replace(text, m => TokenFor(Ip, m.Value));
        text = Ipv6().Replace(text, m => m.Value.Any(Uri.IsHexDigit) && IPAddress.TryParse(m.Value, out var ip)
            && ip.AddressFamily == AddressFamily.InterNetworkV6 ? TokenFor(Ip, m.Value) : m.Value);
        text = Fqdns().Replace(text, m => TokenPattern().IsMatch(m.Value) ? m.Value : TokenFor(Host, m.Value));
        return text;
    }

    /// <summary>
    /// RED-08: tokens of these kinds left as they are on restoring (accounts and emails of an article draft,
    /// then read by the whole organisation); the caller replaces them with a neutral word.
    /// </summary>
    public Pseudonymizer Hold(params string[] kinds)
    {
        held.UnionWith(kinds);
        return this;
    }

    /// <summary>Kind of a token: <c>HOST_3</c> → <c>HOST</c>.</summary>
    public static string KindOf(string token) => token[..token.LastIndexOf('_')];

    /// <summary>Restores the original values in a model answer, except the kinds held back (<see cref="Hold"/>).</summary>
    public string Restore(string text) =>
        TokenPattern().Replace(text, m => held.Contains(KindOf(m.Value)) ? m.Value : valueOf.GetValueOrDefault(m.Value, m.Value));

    /// <summary>Tokens present in a text (restored or not).</summary>
    public static IEnumerable<string> TokensIn(string text) => TokenPattern().Matches(text).Select(m => m.Value).Distinct();

    /// <summary>OPT-25: tokens cited by the answer that this request did not issue (invented by the model).</summary>
    public IReadOnlyList<string> UnknownTokens(string text) =>
        TokenPattern().Matches(text).Select(m => m.Value).Where(t => !valueOf.ContainsKey(t)).Distinct().ToList();
}
