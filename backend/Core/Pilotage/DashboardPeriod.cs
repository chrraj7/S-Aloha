using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Tafarina.Api.Core.Organisation;

namespace Tafarina.Api.Core.Pilotage;

/// <summary>
/// REP-09 : la période d'un onglet va d'un jour à deux ans, le début avant la fin ; 400 sinon.
/// Les onglets rendent un point par jour : la période borne la réponse.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class DashboardPeriodAttribute : ActionFilterAttribute
{
    public const int MaxDays = 731, DefaultDays = 30;
    private const int MinYear = 2000, MaxYear = 2100;

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var from = Date(context, "from");
        var to = Date(context, "to");
        var today = context.HttpContext.RequestServices.GetRequiredService<OrganisationClock>().Today;
        if (Refusal(from, to, today) is { } message) context.Result = new BadRequestObjectResult(new { message });
    }

    private static DateTime? Date(ActionExecutingContext context, string name)
        => context.ActionArguments.TryGetValue(name, out var value) ? (value as DateTime?)?.Date : null;

    /// <summary>Motif du refus, ou null ; sans début ni fin, les 30 derniers jours.</summary>
    public static string? Refusal(DateTime? from, DateTime? to, DateTime today)
    {
        if (from is { Year: < MinYear or > MaxYear } || to is { Year: < MinYear or > MaxYear })
            return $"Période du tableau de bord : des dates entre {MinYear} et {MaxYear}.";
        var last = to ?? today;
        var first = from ?? last.AddDays(1 - DefaultDays);
        if (first > last) return "Période du tableau de bord : le début est après la fin.";
        return (last - first).TotalDays >= MaxDays ? "Période du tableau de bord : deux ans au plus." : null;
    }
}
