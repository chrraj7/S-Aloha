using Microsoft.Extensions.Logging;

namespace SAloha.Agent;

/// <summary>Issue d'un cycle : rapport déposé, ou pas, et délai avant le suivant.</summary>
public sealed record Cycle(bool Reported, TimeSpan Next);

/// <summary>
/// Un cycle de l'agent (CFG-59 à CFG-61, CFG-63) : lire la configuration, s'enrôler avec le jeton
/// s'il n'a pas encore d'identité (puis effacer le jeton du fichier), relever l'inventaire et le
/// déposer. Le journal ne contient jamais ni le jeton ni le secret.
/// </summary>
public sealed class AgentRunner(string configPath, IdentityStore identities, Func<Report> collect, Schedule schedule, ILogger logger,
    Func<AgentConfig, HttpClient>? clientFactory = null) : IDisposable
{
    private readonly Func<AgentConfig, HttpClient> clientFactory = clientFactory ?? AgentApi.CreateClient;
    private (Uri Server, string? CaFile)? clientKey;
    private HttpClient? client;

    public async Task<Cycle> RunAsync(CancellationToken ct)
    {
        AgentConfig config;
        AgentApi api;
        try
        {
            config = AgentConfig.Load(configPath);
            api = new AgentApi(Client(config));
        }
        catch (Exception ex) when (ex is AgentConfigException or IOException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException)
        {
            logger.LogError("Configuration : {Motif}", ex.Message);
            return new Cycle(false, Schedule.MaxRetry);
        }

        Report report;
        try { report = collect(); }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError("Relevé de l'inventaire impossible : {Motif}", ex.Message);
            return new Cycle(false, schedule.AfterFailure());
        }

        var identity = identities.Load();
        if (identity is null)
        {
            if (config.EnrollmentToken is not { } token)
            {
                logger.LogError("Ni identité d'agent ni jeton d'enrôlement : ajouter « enrollmentToken » à {Fichier}.", configPath);
                return new Cycle(false, Schedule.MaxRetry);
            }
            var enrolled = await api.EnrollAsync(new EnrollRequest(token, report.Hostname, report.OperatingSystem, AgentInfo.Version), ct);
            switch (enrolled)
            {
                case ApiResult.Accepted { Identity: { } id }:
                    identities.Save(id);
                    AgentConfig.EraseToken(configPath);
                    logger.LogInformation("Enrôlé auprès de {Serveur} : {Agent}. Jeton d'enrôlement effacé de la configuration.", config.Server, id);
                    identity = id;
                    break;
                case ApiResult.Refused:
                    logger.LogError("Jeton d'enrôlement refusé (expiré, révoqué ou épuisé) : en fournir un nouveau.");
                    return new Cycle(false, Schedule.MaxRetry);
                default:
                    return Failed(enrolled, "Enrôlement");
            }
        }

        var result = await api.ReportAsync(identity, report, ct);
        switch (result)
        {
            case ApiResult.Accepted accepted:
                var next = schedule.AfterSuccess(accepted.IntervalHours);
                logger.LogInformation("Rapport déposé ({Logiciels} logiciels, {Services} services) ; prochain dans {Heures:0.0} h.",
                    report.Software.Count, report.Services.Count, next.TotalHours);
                return new Cycle(true, next);
            case ApiResult.Refused:
                identities.Delete();
                logger.LogError("Identité d'agent refusée (révoquée, ou réenrôlée ailleurs) : effacée.{Suite}",
                    config.EnrollmentToken is null ? " Fournir un nouveau jeton d'enrôlement." : " Nouvel enrôlement avec le jeton de la configuration.");
                return new Cycle(false, config.EnrollmentToken is null ? Schedule.MaxRetry : TimeSpan.Zero);
            default:
                return Failed(result, "Rapport");
        }
    }

    private Cycle Failed(ApiResult result, string step)
    {
        switch (result)
        {
            case ApiResult.TooMany many:
                var wait = schedule.AfterTooMany(many.RetryAfter);
                logger.LogWarning("{Etape} : trop tôt selon S-Aloha ; nouvel essai dans {Minutes:0} min.", step, wait.TotalMinutes);
                return new Cycle(false, wait);
            case ApiResult.Rejected rejected:
                logger.LogError("{Etape} refusé (HTTP {Statut}) : {Motif}", step, rejected.Status, rejected.Message ?? "sans motif");
                return new Cycle(false, TimeSpan.FromHours(schedule.IntervalHours));
            case ApiResult.Failed failed:
                var retry = schedule.AfterFailure();
                logger.LogWarning("{Etape} impossible ({Motif}) ; nouvel essai dans {Minutes:0} min.", step, failed.Reason, retry.TotalMinutes);
                return new Cycle(false, retry);
            default:
                return new Cycle(false, schedule.AfterFailure());
        }
    }

    /// <summary>Un client par adresse et autorité : recréé si la configuration change.</summary>
    private HttpClient Client(AgentConfig config)
    {
        var key = (config.Server, config.CaFile);
        if (client is not null && clientKey == key) return client;
        client?.Dispose();
        client = clientFactory(config);
        clientKey = key;
        return client;
    }

    public void Dispose() => client?.Dispose();
}
