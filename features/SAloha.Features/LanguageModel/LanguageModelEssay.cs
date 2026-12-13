using System.Text.Json;

namespace SAloha.Features.LanguageModel;

/// <summary>
/// OPT-26: the trial of the "Language model" page, a short request that takes the same path as a task:
/// pseudonymisation, call, schema, tokens. The model must copy the token of the host name it received; restored, it gives back
/// the original name. Traced by the API under <c>language-model</c> / <c>test</c> (OPT-27).
/// </summary>
public static class LanguageModelEssay
{
    public const string Feature = "language-model", Task = "test", PromptVersion = "2", Host = "srv-test.example.local";

    public static readonly JsonElement Schema = JsonDocument.Parse("""
        { "type": "object", "required": ["status", "host"], "additionalProperties": false,
          "properties": { "status": { "type": "string", "enum": ["ready"] }, "host": { "type": "string", "maxLength": 100 } } }
        """).RootElement;

    public static LanguageModelTask Build() => new(Feature, Task, PromptVersion,
        "S-Aloha connection test. Answer “ready” in “status”, and copy into “host” the host name from the message, unchanged.",
        $"Connection test from {Host}.", Schema,
        output => output.GetProperty("host").GetString() == Host ? null : "The model did not copy the host name token (OPT-24).");
}
