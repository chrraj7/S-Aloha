namespace SAloha.Api.Core.Itil;

/// <summary>ITIL priority P1–P4 derived from the impact × urgency matrix.</summary>
public static class Priority
{
    public static readonly string[] Impacts = ["Low", "Medium", "High"];
    public static readonly string[] Urgencies = ["Low", "Medium", "High"];

    public static string Compute(string impact, string urgency)
    {
        int i = impact switch { "High" => 3, "Medium" => 2, _ => 1 };
        int u = urgency switch { "High" => 3, "Medium" => 2, _ => 1 };
        return (i + u) switch { 6 => "P1", 5 => "P2", 4 => "P3", _ => "P4" };
    }
}
