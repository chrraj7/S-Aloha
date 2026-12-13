using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.EntityFrameworkCore;
using MimeKit;
using SAloha.Api.Core.Data;
using SAloha.Api.Modules.ServiceConfigurationManagement.Discovery;

namespace SAloha.Api.Core.Platform;

/// <summary>
/// Sending emails through the SMTP set in the console (ADM-60): without encryption, STARTTLS or implicit TLS;
/// authentication if an account is entered. The server's certificate is always checked.
/// </summary>
public class MailSender(AppDbContext db, CredentialVault vault)
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    public async Task<MailSettings?> SettingsAsync() => await db.MailSettings.AsNoTracking().FirstOrDefaultAsync();

    /// <summary>SMTP enabled and complete: emails are sent.</summary>
    public static bool Ready(MailSettings? s) => s is { Enabled: true } && s.Host != "" && s.FromAddress != "";

    /// <summary>Sends a text message; raises an exception if the server refuses it or cannot be reached.</summary>
    public async Task SendAsync(MailSettings s, IEnumerable<string> to, string subject, string body, CancellationToken ct = default)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(s.FromName, s.FromAddress));
        foreach (var address in to) message.To.Add(MailboxAddress.Parse(address));
        message.Subject = subject;
        message.Body = new TextPart("plain") { Text = body };

        using var client = new SmtpClient { Timeout = (int)Timeout.TotalMilliseconds };
        var security = s.Security switch
        {
            MailSettings.Tls => SecureSocketOptions.SslOnConnect,
            MailSettings.StartTls => SecureSocketOptions.StartTls,
            _ => SecureSocketOptions.None,
        };
        await client.ConnectAsync(s.Host, s.Port, security, ct);
        if (!string.IsNullOrWhiteSpace(s.Username))
            await client.AuthenticateAsync(s.Username, s.EncryptedPassword is null ? "" : vault.Unprotect(s.EncryptedPassword), ct);
        await client.SendAsync(new SendRequest(message), ct);
        await client.DisconnectAsync(true, ct);
    }
}
