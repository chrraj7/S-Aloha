namespace SAloha.Api.Core.Audit;

/// <summary>
/// Forced transition (SOC-05): an Admin can override the transition graph with
/// <c>?force=true&amp;reason=…</c>; the reason is required and traced in the audit log. The
/// conditions of the target status are still required.
/// </summary>
public static class ForcedTransition
{
    /// <param name="refusal">Refusal from the graph, or null if the transition is allowed.</param>
    /// <returns>Error to return (400), or Forbidden (403) for a non-Admin who forces.</returns>
    public static (string? Error, bool Forbidden) Apply(HttpContext http, string? refusal)
    {
        if (refusal is null) return (null, false);
        if (http.Request.Query["force"] != "true") return (refusal, false);
        if (!http.User.IsInRole("Admin")) return (null, true);
        var reason = http.Request.Query["reason"].ToString().Trim();
        if (reason.Length == 0) return ("A reason is required to force a transition.", false);
        http.Items[AuditInterceptor.ForcedReasonKey] = reason;
        return (null, false);
    }
}
