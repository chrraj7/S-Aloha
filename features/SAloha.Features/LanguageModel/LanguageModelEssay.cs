using System.Text.Json;

namespace SAloha.Features.LanguageModel;

/// <summary>
/// OPT-26 : l'essai de la page « Modèle de langage », une requête courte qui passe par le même chemin qu'une tâche :
/// pseudonymisation, appel, schéma, jetons. Le modèle doit recopier le jeton du nom d'hôte reçu ; rétabli, il redonne
/// le nom d'origine. Tracé par l'API sous <c>language-model</c> / <c>essai</c> (OPT-27).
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
