using Tafarina.Api.Core.Notifications;

namespace Tafarina.Api.Tests;

/// <summary>SCM-10 : dans un courriel de notification, un exercice mène à sa fiche, sous Pratiques › Continuité.</summary>
public class ExerciseMailLinkTests
{
    [Fact]
    public void Une_notification_d_exercice_mene_a_sa_fiche()
    {
        var notification = new Notification { TargetType = "exercise", TargetId = 12 };
        Assert.Equal("https://tafarina.exemple/continuity/exercises/12", MailDispatch.LinkOf("https://tafarina.exemple", notification));
        // Sans adresse publique, aucun lien.
        Assert.Null(MailDispatch.LinkOf(null, notification));
    }
}
