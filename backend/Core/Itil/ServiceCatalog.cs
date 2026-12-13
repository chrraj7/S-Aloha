using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;

namespace SAloha.Api.Core.Itil;

/// <summary>Record attached to a service of the catalogue (incident, problem, request).</summary>
public interface IServiceBound
{
    int Id { get; }
    /// <summary>SLM-10: service of the catalogue; null for a label unknown to the catalogue.</summary>
    int? ServiceId { get; set; }
    /// <summary>Name of the service, copied from the catalogue (display, reporting, search).</summary>
    string AffectedService { get; set; }
}

/// <summary>
/// SLM-10, INC-20: the service of an incident, a problem or a request is chosen in the catalogue (`ServiceId`); its
/// name is copied into `AffectedService`. A name given without an identifier is looked up in the catalogue ignoring
/// case (API clients, earlier data); unknown, it stays a plain label, without an SLA. SLM-15: a Retired service can no
/// longer be chosen, but stays on the records that carried it.
/// </summary>
public static class ServiceCatalog
{
    public static async Task<string?> ResolveAsync(AppDbContext db, IServiceBound e)
    {
        var entry = db.Entry(e);
        var tracked = e.Id != 0 && entry.State != EntityState.Detached;
        if (e.ServiceId is int id)
        {
            // A new choice: creation, or another service than before.
            var choosing = !tracked || !Equals(entry.Property(nameof(IServiceBound.ServiceId)).OriginalValue, e.ServiceId);
            var s = await db.Services.AsNoTracking().Where(x => x.Id == id)
                .Select(x => new { x.Title, x.Status }).FirstOrDefaultAsync();
            if (s is null) return "Choose a service from the catalogue.";
            if (choosing && s.Status == "Retired") return $"The service “{s.Title}” is retired: choose another one.";
            e.AffectedService = s.Title;
            return null;
        }
        var name = (e.AffectedService ?? "").Trim();
        e.AffectedService = name;
        if (name == "") return null;
        var key = name.ToLower();
        var match = await db.Services.AsNoTracking().Where(x => x.Title.ToLower() == key)
            .OrderBy(x => x.Status == "Retired").ThenBy(x => x.Id)
            .Select(x => new { x.Id, x.Title, x.Status }).FirstOrDefaultAsync();
        if (match is null) return null;
        // By its name: a new choice if the name changes (case ignored).
        var renamed = !tracked || !string.Equals(entry.Property(nameof(IServiceBound.AffectedService)).OriginalValue as string,
                                                 name, StringComparison.OrdinalIgnoreCase);
        if (renamed && match.Status == "Retired") return $"The service “{match.Title}” is retired: choose another one.";
        e.ServiceId = match.Id; e.AffectedService = match.Title;
        return null;
    }
}
