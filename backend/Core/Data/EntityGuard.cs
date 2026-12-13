using System.Text.Json;
using System.Text.Json.Serialization;

namespace SAloha.Api.Core.Data;

/// <summary>
/// A2 (ADR-0016): an EF entity is never serialised by the API. This converter, plugged into
/// MVC's JSON, refuses any type of the model (the <c>DbSet</c>s of <see cref="AppDbContext"/>):
/// a response that would return one fails from the first test that calls it.
/// </summary>
public sealed class EntityGuard : JsonConverterFactory
{
    private static readonly HashSet<Type> Entities = typeof(AppDbContext).GetProperties()
        .Select(p => p.PropertyType)
        .Where(t => t.IsGenericType && t.GetGenericTypeDefinition() == typeof(Microsoft.EntityFrameworkCore.DbSet<>))
        .Select(t => t.GetGenericArguments()[0]).ToHashSet();

    public static bool IsEntity(Type type) => Entities.Contains(type);

    public override bool CanConvert(Type typeToConvert) => Entities.Contains(typeToConvert);

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
        throw new InvalidOperationException(
            $"EF entity “{typeToConvert.Name}” serialised by the API: return or receive a DTO (ADR-0016).");
}
