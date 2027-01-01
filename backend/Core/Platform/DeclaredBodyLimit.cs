using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Tafarina.Api.Core.Platform;

/// <summary>
/// Refuse en 413, avant la lecture du corps, une requête dont la longueur annoncée dépasse le
/// plafond. <see cref="RequestSizeLimitAttribute"/> reste posé à côté : lui coupe aussi un corps
/// sans longueur annoncée, mais seulement là où le serveur sait le faire (Kestrel), et l'action
/// liée à un DTO a déjà tout désérialisé quand elle compte ses lignes.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class DeclaredBodyLimitAttribute(long maxBytes) : Attribute, IResourceFilter, IOrderedFilter
{
    public int Order => int.MinValue;

    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        if (context.HttpContext.Request.ContentLength > maxBytes)
            context.Result = new StatusCodeResult(StatusCodes.Status413PayloadTooLarge);
    }

    public void OnResourceExecuted(ResourceExecutedContext context) { }
}
