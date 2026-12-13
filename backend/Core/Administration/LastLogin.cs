using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;

namespace SAloha.Api.Core.Administration;

/// <summary>
/// ADM-12: date of the last sign-in of an account — nothing else (minimal personal data). Key:
/// the directory account, in lower case.
/// </summary>
public class LastLogin
{
    [Key, MaxLength(200)] public string Username { get; set; } = "";
    public DateTime At { get; set; }

    /// <summary>Successful sign-in: the account's date is updated (or created).</summary>
    public static async Task RecordAsync(AppDbContext db, string username)
    {
        var key = username.ToLowerInvariant();
        var row = await db.LastLogins.FindAsync(key);
        if (row is null) db.LastLogins.Add(new LastLogin { Username = key, At = DateTime.UtcNow });
        else row.At = DateTime.UtcNow;
        await db.SaveChangesAsync();
    }
}

/// <summary>ADM-12: daily purge of the accounts without a sign-in for <c>Admin:LastLoginRetentionMonths</c> (13 months).</summary>
public class LastLoginRetention(IServiceScopeFactory scopes, IConfiguration config, ILogger<LastLoginRetention> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var months = config.GetValue("Admin:LastLoginRetentionMonths", 13);
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var limit = DateTime.UtcNow.AddMonths(-months);
                var purged = await db.LastLogins.Where(l => l.At < limit).ExecuteDeleteAsync(ct);
                if (purged > 0) logger.LogInformation("Last sign-ins: {Count} account(s) inactive for {Months} months erased.", purged, months);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Last sign-ins: purge failed.");
            }
            await Task.Delay(TimeSpan.FromDays(1), ct);
        }
    }
}
