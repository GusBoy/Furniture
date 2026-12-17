using FilterApp.Application.Abstractions;
using FilterApp.Application.Stores;
using FilterApp.Infrastructure.Options;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace FilterApp.Infrastructure.Notifications;

/// <summary>
/// The "app installed" email (subject and text as before). Unlike the legacy mailer it checks the server certificate
/// unless Smtp:AcceptAnyServerCertificate is set, and STARTTLS is required, not optional.
/// </summary>
public sealed class SmtpAppInstalledNotifier(IOptions<SmtpOptions> options) : IAppInstalledNotifier
{
    public const string Subject = "FiltersApp was installed on the new site";

    public static string Body(StoreRecord installation)
    {
        ArgumentNullException.ThrowIfNull(installation);
        return $"FiltersApp was installed on the site https://store-{installation.Store.Value}.mybigcommerce.com/ " +
               $"by client with email {installation.UserEmail}";
    }

    public async Task SendAsync(StoreRecord installation, CancellationToken cancellationToken)
    {
        var o = options.Value;
        if (!o.Enabled)
        {
            return;
        }

        using var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(o.From));
        foreach (var to in o.To.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            message.To.Add(MailboxAddress.Parse(to));
        }

        message.Subject = Subject;
        message.Body = new TextPart("plain") { Text = Body(installation) };

        using var client = new SmtpClient();
        if (o.AcceptAnyServerCertificate)
        {
#pragma warning disable CA5359 // Explicit opt-in for a known self-signed server (the legacy default); off unless configured.
            client.ServerCertificateValidationCallback = (_, _, _, _) => true;
#pragma warning restore CA5359
        }

        await client.ConnectAsync(o.Host, o.Port, o.SslOnConnect ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls, cancellationToken)
            .ConfigureAwait(false);
        if (!string.IsNullOrEmpty(o.UserName))
        {
            await client.AuthenticateAsync(o.UserName, o.Password ?? string.Empty, cancellationToken).ConfigureAwait(false);
        }

        await client.SendAsync(new SendRequest(message), cancellationToken).ConfigureAwait(false);
        await client.DisconnectAsync(quit: true, cancellationToken).ConfigureAwait(false);
    }
}
