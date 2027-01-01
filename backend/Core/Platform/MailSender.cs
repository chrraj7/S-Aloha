using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.EntityFrameworkCore;
using MimeKit;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Modules.ServiceConfigurationManagement.Discovery;

namespace Tafarina.Api.Core.Platform;

/// <summary>
/// Envoi des courriels par le SMTP réglé dans la console (ADM-60) : sans chiffrement,
/// STARTTLS ou TLS implicite ; authentification si un compte est saisi. Le certificat du
/// serveur est toujours vérifié.
/// </summary>
public class MailSender(AppDbContext db, CredentialVault vault)
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    public async Task<MailSettings?> SettingsAsync() => await db.MailSettings.AsNoTracking().FirstOrDefaultAsync();

    /// <summary>SMTP activé et complet : les courriels partent.</summary>
    public static bool Ready(MailSettings? s) => s is { Enabled: true } && s.Host != "" && s.FromAddress != "";

    /// <summary>Envoie un message texte ; lève une exception si le serveur le refuse ou est injoignable.</summary>
    public async Task SendAsync(MailSettings s, IEnumerable<string> to, string subject, string body, CancellationToken ct = default)
    {
        await using var session = Open(s);
        await session.SendAsync(to, subject, body, ct);
    }

    /// <summary>
    /// Une connexion SMTP pour plusieurs courriels du même relevé (#1016) : ouverte au premier envoi, fermée à la fin.
    /// </summary>
    public MailSession Open(MailSettings s) => new(s, vault);
}

/// <summary>
/// Connexion SMTP réutilisée d'un courriel à l'autre. Un envoi en échec lève son exception et ferme la connexion :
/// le suivant en ouvre une neuve, l'échec d'un destinataire n'empêche pas les autres.
/// </summary>
public sealed class MailSession(MailSettings s, CredentialVault vault) : IAsyncDisposable
{
    private SmtpClient? _client;

    public async Task SendAsync(IEnumerable<string> to, string subject, string body, CancellationToken ct = default)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(s.FromName, s.FromAddress));
        foreach (var address in to) message.To.Add(MailboxAddress.Parse(address));
        message.Subject = subject;
        message.Body = new TextPart("plain") { Text = body };
        try
        {
            if (_client is not { IsConnected: true }) await ConnectAsync(ct);
            await _client!.SendAsync(new SendRequest(message), ct);
        }
        catch
        {
            // L'état de la connexion après un refus n'est pas sûr : la suivante repart d'une connexion neuve.
            Close();
            throw;
        }
    }

    private async Task ConnectAsync(CancellationToken ct)
    {
        Close();
        _client = new SmtpClient { Timeout = (int)MailSender.Timeout.TotalMilliseconds };
        var security = s.Security switch
        {
            MailSettings.Tls => SecureSocketOptions.SslOnConnect,
            MailSettings.StartTls => SecureSocketOptions.StartTls,
            _ => SecureSocketOptions.None,
        };
        await _client.ConnectAsync(s.Host, s.Port, security, ct);
        if (!string.IsNullOrWhiteSpace(s.Username))
            await _client.AuthenticateAsync(s.Username, s.EncryptedPassword is null ? "" : vault.Unprotect(s.EncryptedPassword), ct);
    }

    private void Close()
    {
        _client?.Dispose();
        _client = null;
    }

    public async ValueTask DisposeAsync()
    {
        if (_client is { IsConnected: true })
        {
            // Les courriels sont déjà acceptés par le serveur : un QUIT refusé ne change rien à l'envoi.
            try { await _client.DisconnectAsync(true); }
            catch (Exception ex) when (ex is not OperationCanceledException) { }
        }
        Close();
    }
}
