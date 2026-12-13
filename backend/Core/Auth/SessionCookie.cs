namespace SAloha.Api.Core.Auth;

/// <summary>
/// S5 (ADR-0018): HttpOnly session cookie, SameSite=Strict, limited to /api, Secure as soon as the
/// request arrives over HTTPS; and CSRF protection: a request that changes something,
/// authenticated by the cookie, carries the <c>X-S-Aloha: 1</c> header, which a third-party site
/// cannot add. The Authorization header (API clients) is not concerned: a browser never sends it
/// on its own.
/// </summary>
public static class SessionCookie
{
    public const string Name = "saloha_session";
    public const string CsrfHeader = "X-S-Aloha";
    private const string FromCookie = "auth.from-cookie";

    public static CookieOptions Options(HttpRequest request, DateTimeOffset? expires) => new()
    {
        HttpOnly = true, Secure = request.IsHttps, SameSite = SameSiteMode.Strict, Path = "/api",
        Expires = expires, IsEssential = true,
    };

    /// <summary>JwtBearer: without an Authorization header, the token comes from the cookie (and the request keeps it).</summary>
    public static Task ReadToken(Microsoft.AspNetCore.Authentication.JwtBearer.MessageReceivedContext ctx)
    {
        if (string.IsNullOrEmpty(ctx.Request.Headers.Authorization) && ctx.Request.Cookies.TryGetValue(Name, out var token))
        {
            ctx.Token = token;
            ctx.HttpContext.Items[FromCookie] = true;
        }
        return Task.CompletedTask;
    }

    /// <summary>After authentication: a change carried by the cookie without the CSRF header is refused (403).</summary>
    public static async Task CsrfGuard(HttpContext ctx, Func<Task> next)
    {
        var method = ctx.Request.Method;
        var safe = HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method);
        if (!safe && ctx.Items.ContainsKey(FromCookie) && ctx.Request.Headers[CsrfHeader] != "1")
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            await ctx.Response.WriteAsJsonAsync(new { message = "Request refused: CSRF protection header missing." });
            return;
        }
        await next();
    }
}
