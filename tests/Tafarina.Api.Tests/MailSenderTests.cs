using System.Net;
using System.Net.Sockets;
using System.Text;
using Tafarina.Api.Core.Platform;

namespace Tafarina.Api.Tests;

/// <summary>Envoi SMTP réel (ADM-60) contre un serveur factice, sans base ni chiffrement : l'enveloppe et le message.</summary>
public class MailSenderTests
{
    [Fact]
    public async Task ADM_60_le_message_part_avec_son_enveloppe_et_son_contenu()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var server = ServeOnce(listener);
        var settings = new MailSettings
        {
            Enabled = true, Host = "127.0.0.1", Port = ((IPEndPoint)listener.LocalEndpoint).Port,
            Security = MailSettings.NoTls, FromAddress = "support@exemple.test", FromName = "Support",
        };

        // Ni base ni coffre : sans compte SMTP, l'envoi ne lit que les réglages reçus.
        await new MailSender(null!, null!).SendAsync(settings, ["alice@exemple.test", "bob@exemple.test"], "Incident INC-1", "Bonjour.");

        var (commands, data) = await server.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Contains(commands, c => c.StartsWith("MAIL FROM:<support@exemple.test>", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(commands, c => c.StartsWith("RCPT TO:<alice@exemple.test>", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(commands, c => c.StartsWith("RCPT TO:<bob@exemple.test>", StringComparison.OrdinalIgnoreCase));
        Assert.Contains("Subject: Incident INC-1", data);
        Assert.Contains("Bonjour.", data);
    }

    /// <summary>Une session SMTP minimale : rend les commandes reçues et le contenu du message.</summary>
    private static async Task<(List<string> Commands, string Data)> ServeOnce(TcpListener listener)
    {
        using var client = await listener.AcceptTcpClientAsync();
        await using var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.ASCII);
        await using var writer = new StreamWriter(stream, Encoding.ASCII) { NewLine = "\r\n", AutoFlush = true };
        var commands = new List<string>();
        var data = new StringBuilder();
        await writer.WriteLineAsync("220 factice ESMTP");
        while (await reader.ReadLineAsync() is { } line)
        {
            commands.Add(line);
            if (line.StartsWith("DATA", StringComparison.OrdinalIgnoreCase))
            {
                await writer.WriteLineAsync("354 Envoyez le message");
                while (await reader.ReadLineAsync() is { } content && content != ".") data.AppendLine(content);
                await writer.WriteLineAsync("250 OK");
            }
            else if (line.StartsWith("QUIT", StringComparison.OrdinalIgnoreCase))
            {
                await writer.WriteLineAsync("221 Au revoir");
                break;
            }
            else await writer.WriteLineAsync("250 OK");
        }
        return (commands, data.ToString());
    }
}
