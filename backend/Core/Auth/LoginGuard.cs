using System.Globalization;
using System.Text;

namespace Tafarina.Api.Core.Auth;

/// <summary>
/// Échecs de connexion, comptés par identifiant et par minute. Jamais par adresse : derrière un
/// reverse proxy ou à la sortie d'un bureau, beaucoup d'utilisateurs partagent la même, et une équipe qui se connecte à la même heure serait refusée.
/// Une connexion réussie ne compte pas. L'essai est réservé avant l'appel à l'annuaire, pour que des
/// essais simultanés ne passent pas la limite.
/// </summary>
public sealed class LoginGuard(int maxFailures)
{
    private const int MaxKeyLength = 256;
    private readonly Lock gate = new();
    private readonly Dictionary<string, int> attempts = [];
    private long window;

    private static long Minute(DateTime now) => now.Ticks / TimeSpan.TicksPerMinute;

    /// <summary>Réserve un essai ; faux si l'identifiant a épuisé ceux de la minute.</summary>
    public bool TryBegin(string username, DateTime now)
    {
        var key = Key(username);
        lock (gate)
        {
            // Une minute commencée efface la précédente : la table ne grossit pas sans fin.
            if (window != Minute(now)) { attempts.Clear(); window = Minute(now); }
            var count = attempts.GetValueOrDefault(key);
            if (count >= maxFailures) return false;
            attempts[key] = count + 1;
            return true;
        }
    }

    /// <summary>Rend l'essai réservé à <paramref name="begun"/> : connexion réussie, ou annuaire injoignable.</summary>
    public void Forgive(string username, DateTime begun)
    {
        var key = Key(username);
        lock (gate)
        {
            if (window != Minute(begun) || !attempts.TryGetValue(key, out var count)) return;
            if (count <= 1) attempts.Remove(key); else attempts[key] = count - 1;
        }
    }

    /// <summary>Secondes avant la minute suivante (en-tête Retry-After).</summary>
    public static int RetryAfter(DateTime now) => 60 - now.Second;

    /// <summary>L'annuaire ignore la casse, les accents et les espaces superflus : le compteur aussi.</summary>
    private static string Key(string username)
    {
        var key = new StringBuilder();
        foreach (var c in (username.Length > MaxKeyLength ? username[..MaxKeyLength] : username).Normalize(NormalizationForm.FormKD))
            if (!char.IsWhiteSpace(c) && !char.IsControl(c)
                && CharUnicodeInfo.GetUnicodeCategory(c) is not (UnicodeCategory.NonSpacingMark or UnicodeCategory.Format))
                key.Append(char.ToLowerInvariant(c));
        return key.ToString();
    }
}
