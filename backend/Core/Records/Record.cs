using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Perimeters;

namespace Tafarina.Api.Core.Records;

/// <summary>
/// Socle commun des enregistrements de processus (incident, demande,
/// changement, CI…) : référence, titre, statut, responsable AD et traçabilité.
/// Classe non mappée : chaque processus a sa propre table.
/// </summary>
public abstract class Record : IHasReference, IHasPerimeter
{
    public int Id { get; set; }
    /// <summary>Périmètre de l'enregistrement (PER-04) ; « Organisation » par défaut (PER-10).</summary>
    public int PerimeterId { get; set; } = Perimeter.DefaultId;
    [MaxLength(20)] public string Reference { get; set; } = "";
    [MaxLength(200)] public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    [MaxLength(30)] public string Status { get; set; } = "";
    // Responsable (assigné, propriétaire…) : utilisateur ou groupe AD.
    [MaxLength(10)] public string? OwnerType { get; set; }          // User | Group
    [MaxLength(200)] public string? OwnerId { get; set; }           // sAMAccountName ou nom du groupe
    [MaxLength(250)] public string? OwnerDisplayName { get; set; }
    [MaxLength(100)] public string CreatedBy { get; set; } = "";
    [MaxLength(200)] public string CreatedByDisplayName { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>Champs communs des DTO de création et de modification.</summary>
public interface IRecordDto
{
    string Title { get; }
    string? Description { get; }
    string? Status { get; }
    string? OwnerType { get; }
    string? OwnerId { get; }
    string? OwnerDisplayName { get; }
    /// <summary>Périmètre choisi (PER-04) ; null : celui de l'utilisateur s'il n'en a qu'un, ou inchangé.</summary>
    int? PerimeterId { get; }
}

/// <summary>Contrôle des valeurs fermées (statuts, types…) : message d'erreur ou null.</summary>
public static class Allowed
{
    public static string? Check(string label, string? value, IReadOnlyCollection<string> allowed, bool optional = false) =>
        (optional && string.IsNullOrEmpty(value)) || (value is not null && allowed.Contains(value))
            ? null
            : $"{label} invalide : « {value} ». Valeurs admises : {string.Join(", ", allowed)}.";
}

/// <summary>
/// Les colonnes de date sont en <c>timestamptz</c> : Npgsql refuse une date
/// sans fuseau. Une date reçue sans fuseau (« 2026-10-12 ») est lue en UTC.
/// </summary>
public static class Dates
{
    public static DateTime? Utc(DateTime? d) => d?.Kind switch
    {
        null => null,
        DateTimeKind.Utc => d,
        DateTimeKind.Local => d.Value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(d.Value, DateTimeKind.Utc)
    };

    /// <summary>Date décalée de <paramref name="businessDays"/> jours ouvrés (samedi et dimanche exclus).</summary>
    public static DateTime AddBusinessDays(DateTime start, int businessDays)
    {
        var cur = start;
        while (businessDays > 0)
        {
            cur = cur.AddDays(1);
            if (cur.DayOfWeek != DayOfWeek.Saturday && cur.DayOfWeek != DayOfWeek.Sunday)
                businessDays--;
        }
        return cur;
    }
}

/// <summary>
/// SOC-11 : un registre lu sans <c>page</c> rend au plus ce nombre de lignes, dans l'ordre demandé
/// (du plus récent au plus ancien par défaut), avec son total dans <c>X-Total-Count</c> ; un client qui
/// veut tout pagine. Borne la mémoire d'une seule lecture sur une grosse base.
/// </summary>
public static class RecordLimits
{
    public const int WithoutPage = 1000;
}

/// <summary>
/// Longueurs maximales ([MaxLength]) contrôlées avant l'enregistrement : sans
/// cela, PostgreSQL refuse la ligne et le client reçoit une 500 sans motif.
/// </summary>
public static class Lengths
{
    public static string? Check(object entity)
    {
        foreach (var prop in entity.GetType().GetProperties())
        {
            var max = prop.GetCustomAttribute<MaxLengthAttribute>()?.Length;
            if (max is null || prop.PropertyType != typeof(string)) continue;
            if (prop.GetValue(entity) is string v && v.Length > max)
                return $"Le champ « {char.ToLowerInvariant(prop.Name[0])}{prop.Name[1..]} » dépasse {max} caractères ({v.Length}).";
        }
        return null;
    }
}

/// <summary>
/// Transitions contraintes (SOC-05) : le graphe d'une pratique liste, pour
/// chaque statut, les statuts accessibles ; un statut sans successeur est final.
/// </summary>
public static class StatusGraph
{
    public static string? Check(IReadOnlyDictionary<string, string[]> graph, string from, string to)
    {
        if (from == to || (graph.TryGetValue(from, out var next) && next.Contains(to))) return null;
        var allowed = graph.GetValueOrDefault(from, []);
        return $"Transition de « {from} » vers « {to} » non permise. " + (allowed.Length == 0
            ? $"« {from} » est un statut final."
            : $"Depuis « {from} » : {string.Join(", ", allowed.Select(s => $"« {s} »"))}.");
    }

    /// <summary>Graphe sans contrainte : chaque statut mène à tous les autres (SOC-04).</summary>
    public static Dictionary<string, string[]> Free(string[] statuses) =>
        statuses.ToDictionary(s => s, s => statuses.Where(o => o != s).ToArray());
}
