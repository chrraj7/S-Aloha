using System.Text.RegularExpressions;

namespace Tafarina.Features.AssistedDrafting;

/// <summary>
/// RED-07 : les faits vérifiables d'un brouillon doivent figurer dans les sources envoyées. Toute référence
/// (<c>INC-2026-0042</c>), toute date (<c>JJ/MM/AAAA</c>), toute heure (<c>HH:mm</c>, à la minute près ; avec sa date, la
/// paire entière), tout nombre de deux chiffres ou plus. Une date ou une heure écrite sous une autre forme (« le 7
/// décembre », « vers 9 h », « 8/12/2026 », « 9:47 », « 2026-12-07 ») compte comme absente, sauf si les sources l'écrivent
/// ainsi, mot pour mot ; chacune de ses occurrences est contrôlée. Un fait figure dans les sources s'il y paraît entier : ni
/// « 8:47 » dans « 08:47 », ni « INC-2026-004 » dans « INC-2026-0041 ». Les jetons de pseudonymisation sont contrôlés par
/// le connecteur (OPT-25). Ce contrôle ne dit pas qu'un texte est juste : il empêche qu'un fait vérifiable soit inventé.
/// </summary>
public static partial class Facts
{
    [GeneratedRegex(@"\b[A-Z]{2,5}-\d{4}-\d{3,6}\b")] private static partial Regex References();
    // Jour, mois ou heure à un ou deux chiffres : une forme à un chiffre est reconnue, puis comparée telle quelle.
    [GeneratedRegex(@"(?<![\d/])(?<date>\d{1,2}/\d{1,2}/\d{4})(?:\s+(?:à\s+)?(?<time>\d{1,2}:\d{2}))?(?![\d/:])")] private static partial Regex Dates();
    [GeneratedRegex(@"(?<![\d:])\d{1,2}:\d{2}(?![\d:])")] private static partial Regex Times();
    [GeneratedRegex(@"^\d{2}/\d{2}/\d{4}$")] private static partial Regex ExactDate();
    [GeneratedRegex(@"^\d{2}:\d{2}$")] private static partial Regex ExactTime();
    // Formes non admises : « 9 h », « 9h30 », « 09 h 15 », « 9 heures », « le 7 décembre », « 7 déc. », dates ISO, « 7/12 ».
    [GeneratedRegex(@"(?<![\w])\d{1,2}\s?(?:heures?|h)(?:\s?\d{2})?(?![\w])", RegexOptions.IgnoreCase)] private static partial Regex Hours();
    [GeneratedRegex(@"\b\d{1,2}(?:er)?\s+(?:janv|févr|fevr|mars|avr|mai|juin|juil|août|aout|sept|oct|nov|déc|dec)[a-zéû]*\.?", RegexOptions.IgnoreCase)]
    private static partial Regex Spelled();
    [GeneratedRegex(@"\b\d{4}-\d{2}-\d{2}\b")] private static partial Regex Iso();
    [GeneratedRegex(@"(?<![\d/])\d{1,2}/\d{1,2}(?![\d/])")] private static partial Regex Short();
    [GeneratedRegex(@"(?<!\d)\d{2,}(?!\d)")] private static partial Regex Numbers();
    [GeneratedRegex(@"\b(?:IP|MAC|HOTE|SERIE|COMPTE|COURRIEL)_\d+\b")] private static partial Regex Tokens();

    private const string OtherForm = "date ou heure hors du format JJ/MM/AAAA HH:mm";

    /// <summary>Le premier fait du brouillon absent des sources, décrit pour la trace ; null si tous y figurent.</summary>
    public static string? Missing(string draft, string sources)
    {
        // Les jetons laissés tels quels (comptes d'un article, RED-08) ne sont pas des nombres : le connecteur les a contrôlés.
        draft = Tokens().Replace(draft, " ");
        foreach (Match m in References().Matches(draft))
            if (!In(sources, m.Value)) return Absent("référence", m.Value);
        var rest = References().Replace(draft, " ");
        foreach (Match m in Dates().Matches(rest))
        {
            var (date, time) = (m.Groups["date"].Value, m.Groups["time"]);
            var fact = time.Success ? $"{date} {time.Value}" : date;
            if (In(sources, fact)) continue;
            var exact = ExactDate().IsMatch(date) && (!time.Success || ExactTime().IsMatch(time.Value));
            return Absent(!exact ? OtherForm : time.Success ? "date et heure" : "date", m.Value);
        }
        rest = Dates().Replace(rest, " ");
        foreach (Match m in Times().Matches(rest))
            if (!In(sources, m.Value)) return Absent(ExactTime().IsMatch(m.Value) ? "heure" : OtherForm, m.Value);
        rest = Times().Replace(rest, " ");
        foreach (var other in new[] { Iso(), Spelled(), Hours(), Short() })
        {
            foreach (Match m in other.Matches(rest))
                if (!In(sources, m.Value.Trim())) return Absent(OtherForm, m.Value);
            rest = other.Replace(rest, " ");
        }
        var known = Numbers().Matches(sources).Select(m => m.Value).ToHashSet();
        foreach (Match m in Numbers().Matches(rest))
            if (!known.Contains(m.Value)) return Absent("nombre", m.Value);
        return null;
    }

    /// <summary>Le fait paraît entier dans les sources : ni lettre, ni chiffre, ni « / », « : » ou « - » qui le prolonge.</summary>
    private static bool In(string sources, string fact) =>
        Regex.IsMatch(sources, $@"(?<![\w/:-]){Regex.Escape(fact)}(?![\w/:-])", RegexOptions.CultureInvariant);

    private static string Absent(string kind, string value) => $"Fait absent des sources ({kind}) : « {value.Trim()} ».";
}
