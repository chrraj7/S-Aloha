using System.Text.RegularExpressions;

namespace SAloha.Features.AssistedDrafting;

/// <summary>
/// RED-07: the verifiable facts of a draft must appear in the sources sent. Any reference
/// (<c>INC-2026-0042</c>), any date (<c>DD/MM/YYYY</c>), any time (<c>HH:mm</c>, to the minute; with its date, the
/// whole pair), any number of two digits or more. A date or a time written in another form ("on 7
/// December", "around 9", "8/12/2026", "9:47", "2026-12-07") counts as absent, unless the sources write it
/// that way, word for word; each of its occurrences is checked. A fact appears in the sources if it appears there whole: neither
/// "8:47" in "08:47", nor "INC-2026-004" in "INC-2026-0041". The pseudonymisation tokens are checked by
/// the connector (OPT-25). This check does not say that a text is right: it prevents a verifiable fact from being invented.
/// </summary>
public static partial class Facts
{
    [GeneratedRegex(@"\b[A-Z]{2,5}-\d{4}-\d{3,6}\b")] private static partial Regex References();
    // Day, month or hour with one or two digits: a one-digit form is recognised, then compared as it is.
    [GeneratedRegex(@"(?<![\d/])(?<date>\d{1,2}/\d{1,2}/\d{4})(?:\s+(?:at\s+)?(?<time>\d{1,2}:\d{2}))?(?![\d/]|:\d)")] private static partial Regex Dates();
    [GeneratedRegex(@"(?<![\d:])\d{1,2}:\d{2}(?!\d|:\d)")] private static partial Regex Times();
    [GeneratedRegex(@"^\d{2}/\d{2}/\d{4}$")] private static partial Regex ExactDate();
    [GeneratedRegex(@"^\d{2}:\d{2}$")] private static partial Regex ExactTime();
    // Forms not accepted: "9 am", "9.30pm", "9 o'clock", "7 December", "December 7th", "7 Dec.", ISO dates, "7/12".
    [GeneratedRegex(@"(?<![\w])\d{1,2}(?:[.:]\d{2})?\s?(?:am|pm|a\.m\.|p\.m\.|o'clock|hours?|h)(?![\w])", RegexOptions.IgnoreCase)] private static partial Regex Hours();
    [GeneratedRegex(@"\b(?:\d{1,2}(?:st|nd|rd|th)?\s+(?:of\s+)?(?:january|february|march|april|may|june|july|august|september|october|november|december|jan|feb|mar|apr|jun|jul|aug|sept|sep|oct|nov|dec)|(?:january|february|march|april|may|june|july|august|september|october|november|december|jan|feb|mar|apr|jun|jul|aug|sept|sep|oct|nov|dec)\.?\s+\d{1,2}(?:st|nd|rd|th)?)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Spelled();
    [GeneratedRegex(@"\b\d{4}-\d{2}-\d{2}\b")] private static partial Regex Iso();
    [GeneratedRegex(@"(?<![\d/])\d{1,2}/\d{1,2}(?![\d/])")] private static partial Regex Short();
    [GeneratedRegex(@"(?<!\d)\d{2,}(?!\d)")] private static partial Regex Numbers();
    [GeneratedRegex(@"\b(?:IP|MAC|HOST|SERIAL|ACCOUNT|EMAIL)_\d+\b")] private static partial Regex Tokens();

    private const string OtherForm = "date or time outside the DD/MM/YYYY HH:mm format";

    /// <summary>The first fact of the draft absent from the sources, described for the trace; null if all appear.</summary>
    public static string? Missing(string draft, string sources)
    {
        // The tokens left as they are (accounts of an article, RED-08) are not numbers: the connector has checked them.
        draft = Tokens().Replace(draft, " ");
        foreach (Match m in References().Matches(draft))
            if (!In(sources, m.Value)) return Absent("reference", m.Value);
        var rest = References().Replace(draft, " ");
        foreach (Match m in Dates().Matches(rest))
        {
            var (date, time) = (m.Groups["date"].Value, m.Groups["time"]);
            var fact = time.Success ? $"{date} {time.Value}" : date;
            if (In(sources, fact)) continue;
            var exact = ExactDate().IsMatch(date) && (!time.Success || ExactTime().IsMatch(time.Value));
            return Absent(!exact ? OtherForm : time.Success ? "date and time" : "date", m.Value);
        }
        rest = Dates().Replace(rest, " ");
        foreach (Match m in Times().Matches(rest))
            if (!In(sources, m.Value)) return Absent(ExactTime().IsMatch(m.Value) ? "time" : OtherForm, m.Value);
        rest = Times().Replace(rest, " ");
        foreach (var other in new[] { Iso(), Spelled(), Hours(), Short() })
        {
            foreach (Match m in other.Matches(rest))
                if (!In(sources, m.Value.Trim())) return Absent(OtherForm, m.Value);
            rest = other.Replace(rest, " ");
        }
        var known = Numbers().Matches(sources).Select(m => m.Value).ToHashSet();
        foreach (Match m in Numbers().Matches(rest))
            if (!known.Contains(m.Value)) return Absent("number", m.Value);
        return null;
    }

    /// <summary>The fact appears whole in the sources: no letter, digit, "/", ":" or "-" extends it.</summary>
    private static bool In(string sources, string fact) =>
        Regex.IsMatch(sources, $@"(?<![\w/:-]){Regex.Escape(fact)}(?![\w/:-])", RegexOptions.CultureInvariant);

    private static string Absent(string kind, string value) => $"Fact missing from the sources ({kind}): “{value.Trim()}”.";
}
