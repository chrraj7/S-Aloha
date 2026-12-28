using Tafarina.Api.Modules.ServiceContinuityManagement;

namespace Tafarina.Api.Tests;

/// <summary>SCM-18, ORG-11 : le journal trace une correction de T0 à l'heure de l'organisation, pas en UTC.</summary>
public class ExerciseStartCorrectionTests
{
    [Fact]
    public void La_correction_de_T0_s_ecrit_a_l_heure_de_l_organisation_fuseau_nomme()
    {
        var paris = TimeZoneInfo.FindSystemTimeZoneById("Europe/Paris");
        // 10:34 et 07:54 UTC un 22 décembre : 11:34 et 08:54 à Paris.
        var text = ExerciseOperationController.StartCorrectionText(new DateTime(2026, 12, 22, 10, 34, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 22, 7, 54, 0, DateTimeKind.Utc), paris, "Opération menée sur le papier.");
        Assert.Equal("Départ de l'opération (T0) corrigé : 22/12/2026 11:34 → 22/12/2026 08:54 (heure de l'organisation, Europe/Paris). "
            + "Motif : Opération menée sur le papier.", text);
        Assert.DoesNotContain("UTC", text);
    }
}

/// <summary>SCM-33 : une reprise mesurée compte aux indicateurs, qu'elle vienne d'une conduite ou d'une réalisation sans conduite.</summary>
public class ContinuityMeasuredRecoveriesTests
{
    [Fact]
    public void Une_reprise_enregistree_sans_conduite_compte_comme_une_reprise_prononcee()
    {
        var conducted = new ExerciseService { ServiceId = 1, RecoveryHours = 3.3m, RecoveredAt = new DateTime(2026, 12, 22, 9, 0, 0, DateTimeKind.Utc) };
        var realized = new ExerciseService { ServiceId = 2, RecoveryHours = 1.9m };
        var notRecovered = new ExerciseService { ServiceId = 3, NotRecovered = true };
        Assert.Equal([1, 2], ContinuityIndicators.MeasuredRecoveries([conducted, realized, notRecovered]).Select(s => s.ServiceId));
    }
}

/// <summary>SCM-10 : la participation du programme annuel se compte comme au reporting, présents sur désignés.</summary>
public class ProgrammeParticipationTests
{
    [Fact]
    public void Une_presence_non_notee_compte_parmi_les_designes_pas_parmi_les_presents()
    {
        ExerciseParticipant P(bool? present) => new() { PrincipalType = "User", PrincipalId = Guid.NewGuid().ToString("N"), Present = present };
        // Trois présents, un absent, deux présences non notées : 3 sur 6, et non 3 sur 4.
        Assert.Equal(50, ExerciseProgrammeController.ParticipationRate([P(true), P(true), P(true), P(false), P(null), P(null)]));
        Assert.Null(ExerciseProgrammeController.ParticipationRate([]));
    }
}

/// <summary>SCM-04 : la fin d'une opération exige la présence de chaque participant.</summary>
public class FinishPresencesTests
{
    [Fact]
    public void Une_presence_manquante_est_nommee_toutes_notees_rien_ne_manque()
    {
        List<ExerciseParticipant> participants =
        [
            new() { PrincipalType = "User", PrincipalId = "Fara.Rasoa", PrincipalDisplayName = "Fara Rasoa" },
            new() { PrincipalType = "Group", PrincipalId = "Astreinte", PrincipalDisplayName = "Astreinte" },
        ];
        Assert.Equal("Noter la présence de chaque participant pour terminer l'opération : il manque Astreinte et 1 autre(s).",
            ExerciseOperationController.MissingPresence(participants, new HashSet<string>()));
        Assert.Equal("Noter la présence de chaque participant pour terminer l'opération : il manque Astreinte.",
            ExerciseOperationController.MissingPresence(participants, new HashSet<string> { "User:fara.rasoa" }));
        Assert.Null(ExerciseOperationController.MissingPresence(participants, new HashSet<string> { "User:fara.rasoa", "Group:astreinte" }));
        Assert.Null(ExerciseOperationController.MissingPresence([], new HashSet<string>()));
        // La même exigence vaut à une réalisation sans conduite, dite dans ses mots.
        Assert.StartsWith("Noter la présence de chaque participant pour enregistrer la réalisation : il manque",
            ExerciseOperationController.MissingPresence(participants, new HashSet<string>(), "enregistrer la réalisation"));
    }
}
