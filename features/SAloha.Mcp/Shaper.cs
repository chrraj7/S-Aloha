using System.Text.Json;
using System.Text.Json.Nodes;

namespace SAloha.Mcp;

/// <summary>
/// Shaping of an API response for the MCP client. MCP-07: in each object, the text values entered
/// by users (titles, descriptions, comments, reasons, names) go under the <c>userEntered</c> key,
/// which the server's instructions designate as data; only the structure fields (reference, status, type,
/// dates, identifiers, values of a fixed list) stay alongside. An unknown field is treated as entered.
/// MCP-08: lists cut at <see cref="McpLimits.MaxResults"/> items, texts at <see cref="McpLimits.MaxTextLength"/>
/// characters; <see cref="Truncated"/> says so.
/// </summary>
public sealed class Shaper(McpLimits limits)
{
    public const string UserEntered = "userEntered";

    private static readonly HashSet<string> Structural = new(StringComparer.OrdinalIgnoreCase)
    {
        "reference", "status", "type", "targetType", "ownerType", "visibility", "priority", "impact", "urgency",
        "criticality", "environment", "ciType", "role", "channel", "relation", "field", "feature", "basis", "state",
        "username", "author", "createdBy", "updatedBy", "category", "changeType", "risk",
        // CAR-21: computed keys and nature of the map (nodes, edges, gaps).
        "kind", "key", "source", "target",
    };

    /// <summary>True as soon as a list or a text has been cut.</summary>
    public bool Truncated { get; private set; }

    public JsonNode? Shape(JsonNode? node) => node switch
    {
        null => null,
        JsonObject o => ShapeObject(o),
        JsonArray a => ShapeArray(a),
        JsonValue v when v.GetValueKind() == JsonValueKind.String => JsonValue.Create(Cut(v.GetValue<string>())),
        _ => node.DeepClone(),
    };

    /// <summary>Structure field: never entered freely (dates, identifiers, values of a fixed list).</summary>
    public static bool IsStructural(string key) =>
        Structural.Contains(key) || key.EndsWith("At", StringComparison.Ordinal) || key.EndsWith("Date", StringComparison.Ordinal)
        || key.EndsWith("Id", StringComparison.Ordinal);

    private JsonObject ShapeObject(JsonObject source)
    {
        var shaped = new JsonObject();
        var entered = new JsonObject();
        foreach (var (key, value) in source)
        {
            if (value is JsonValue v && v.GetValueKind() == JsonValueKind.String && !IsStructural(key))
                entered[key] = JsonValue.Create(Cut(v.GetValue<string>()));
            else
                shaped[key] = Shape(value);
        }
        if (entered.Count > 0) shaped[UserEntered] = entered;
        return shaped;
    }

    private JsonArray ShapeArray(JsonArray source)
    {
        if (source.Count > limits.MaxResults) Truncated = true;
        return new JsonArray(source.Take(Math.Max(1, limits.MaxResults)).Select(Shape).ToArray());
    }

    private string Cut(string text)
    {
        var max = Math.Max(1, limits.MaxTextLength);
        if (text.Length <= max) return text;
        Truncated = true;
        // A surrogate pair is not cut in two.
        if (char.IsHighSurrogate(text[max - 1])) max--;
        return text[..max] + "…";
    }
}
