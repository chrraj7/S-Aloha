using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Notifications;
using Tafarina.Api.Modules.ServiceLevelManagement;

namespace Tafarina.Api.Modules.ServiceContinuityManagement;

/// <summary>SCM-23 : les notifications de la continuité — à qui va chaque événement, et ceux qu'aucune action ne déclenche.</summary>
public static class ExerciseNotifications
{
    private static string Cut(string ev) => ev.Length > 200 ? ev[..200] : ev;

    /// <summary>Aux participants de l'exercice, utilisateurs et groupes.</summary>
    public static void Participants(Notifier n, ContinuityExercise e, string ev)
    {
        foreach (var p in e.Participants) n.ToPrincipal(e, "exercise", p.PrincipalType, p.PrincipalId, Cut(ev));
    }

    /// <summary>À l'organisateur et aux gestionnaires du périmètre de l'exercice.</summary>
    public static void Leads(Notifier n, ContinuityExercise e, string ev)
    {
        n.ToOwner(e, "exercise", Cut(ev));
        n.ToManagers(e, "exercise", Cut(ev));
    }

    /// <summary>
    /// Au responsable d'un service et aux gestionnaires de son périmètre : la notification ouvre le service, que tous deux
    /// voient, et nomme l'exercice.
    /// </summary>
    public static void Service(Notifier n, ItService s, string ev)
    {
        n.ToOwner(s, "service", Cut(ev));
        n.ToManagers(s, "service", Cut(ev));
    }

    /// <summary>Le nom d'une étape pour qui gère l'exercice : celui d'un CI d'un autre périmètre ne sort pas du sien.</summary>
    public static string StepName(ContinuityExercise e, ExerciseStep s) => s.CiPerimeterId is { } p && p != e.PerimeterId ? "un CI d'un autre périmètre" : s.Title;

    /// <summary>
    /// Les événements datés, relevés par la tâche périodique, une fois chacun (<paramref name="fresh"/>) : J-7 d'un exercice
    /// Préparé ; exercice et retour d'expérience en retard (SCM-22) ; service à exercer (SCM-21), preuve à confirmer (SCM-37) ;
    /// reprise projetée au-delà du RTO cible, une fois par service (SCM-25).
    /// </summary>
    public static async Task<int> DatedAsync(AppDbContext db, Notifier notify, DateTime today, DateTime now, Func<string, int, string, bool> fresh)
    {
        var count = 0;
        var soon = await db.ContinuityExercises.AsNoTracking().Include(e => e.Participants)
            .Where(e => e.Status == "Préparé" && e.PlannedOn >= today && e.PlannedOn <= today.AddDays(7)).ToListAsync();
        foreach (var e in soon)
        {
            var ev = $"Exercice à 7 jours ou moins : prévu le {e.PlannedOn!.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}";
            if (!fresh("exercise", e.Id, ev)) continue;
            Participants(notify, e, ev);
            notify.ToOwner(e, "exercise", ev);
            count++;
        }

        var set = await ContinuityFollowUps.ComputeAsync(db, today, now);   // les relances notifiées ne dépendent pas du fuseau
        foreach (var x in set.LateExercises.Concat(set.Services))
        {
            if (string.IsNullOrWhiteSpace(x.OwnerId) || !fresh(x.Type, x.Id, Cut(x.Status))) continue;
            notify.ToPrincipal(x.PerimeterId, x.Type, x.Id, x.Reference, x.Title, x.OwnerType, x.OwnerId, Cut(x.Status));
            count++;
        }
        foreach (var x in set.Projected)
        {
            if (!fresh(x.Type, x.Id, Cut(x.Status))) continue;
            notify.ToPrincipal(x.PerimeterId, x.Type, x.Id, x.Reference, x.Title, x.OwnerType, x.OwnerId, Cut(x.Status));
            notify.ToManagers(x.PerimeterId, x.Type, x.Id, x.Reference, x.Title, Cut(x.Status));
            count++;
        }
        return count;
    }
}
