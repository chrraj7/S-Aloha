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
            logger.LogError("Configuration: {Reason}", ex.Message);
            return new Cycle(false, Schedule.MaxRetry);
        }

        Report report;
        try { report = collect(); }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError("Cannot read the inventory: {Reason}", ex.Message);
            return new Cycle(false, schedule.AfterFailure());
        }

        var identity = identities.Load();
        if (identity is null)
        {
            if (config.EnrollmentToken is not { } token)
            {
                logger.LogError("No agent identity and no enrolment token: add “enrollmentToken” to {File}.", configPath);
                return new Cycle(false, Schedule.MaxRetry);
            }
            var enrolled = await api.EnrollAsync(new EnrollRequest(token, report.Hostname, report.OperatingSystem, AgentInfo.Version), ct);
            switch (enrolled)
            {
                case ApiResult.Accepted { Identity: { } id }:
                    identities.Save(id);
                    AgentConfig.EraseToken(configPath);
                    logger.LogInformation("Enrolled with {Server}: {Agent}. Enrolment token erased from the configuration.", config.Server, id);
                    identity = id;
                    break;
                case ApiResult.Refused:
                    logger.LogError("Enrolment token refused (expired, revoked or used up): provide a new one.");
                    return new Cycle(false, Schedule.MaxRetry);
                default:
                    return Failed(enrolled, "Enrolment");
            }
        }

        var result = await api.ReportAsync(identity, report, ct);
        switch (result)
        {
            case ApiResult.Accepted accepted:
                var next = schedule.AfterSuccess(accepted.IntervalHours);
                logger.LogInformation("Report submitted ({Software} software, {Services} services); next in {Hours:0.0} h.",
                    report.Software.Count, report.Services.Count, next.TotalHours);
                return new Cycle(true, next);
            case ApiResult.Refused:
                identities.Delete();
                logger.LogError("Agent identity refused (revoked, or enrolled again elsewhere): erased.{Next}",
                    config.EnrollmentToken is null ? " Provide a new enrolment token." : " Enrolling again with the token from the configuration.");
                return new Cycle(false, config.EnrollmentToken is null ? Schedule.MaxRetry : TimeSpan.Zero);
            default:
                return Failed(result, "Report");
        }
    }

    private Cycle Failed(ApiResult result, string step)
    {
        switch (result)
        {
            case ApiResult.TooMany many:
                var wait = schedule.AfterTooMany(many.RetryAfter);
                logger.LogWarning("{Step}: too early according to S-Aloha; retrying in {Minutes:0} min.", step, wait.TotalMinutes);
                return new Cycle(false, wait);
            case ApiResult.Rejected rejected:
                logger.LogError("{Step} refused (HTTP {Status}): {Reason}", step, rejected.Status, rejected.Message ?? "no reason given");
                return new Cycle(false, TimeSpan.FromHours(schedule.IntervalHours));
            case ApiResult.Failed failed:
                var retry = schedule.AfterFailure();
                logger.LogWarning("{Step} failed ({Reason}); retrying in {Minutes:0} min.", step, failed.Reason, retry.TotalMinutes);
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
