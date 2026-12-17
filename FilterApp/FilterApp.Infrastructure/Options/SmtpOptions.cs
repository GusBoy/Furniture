using System.ComponentModel.DataAnnotations;

namespace FilterApp.Infrastructure.Options;

/// <summary>
/// The install notification ("Smtp" section; legacy: system.net/mailSettings, SendEmailNotification,
/// SendEmailNotificationEmails). Password is a secret: user-secrets or environment, never appsettings.json.
/// </summary>
public sealed class SmtpOptions : IValidatableObject
{
    public const string Section = "Smtp";

    public bool Enabled { get; set; }

    public string Host { get; set; } = string.Empty;

    [Range(1, 65535)]
    public int Port { get; set; } = 587;

    /// <summary>True: TLS from the first byte (port 465). False: STARTTLS, required.</summary>
    public bool SslOnConnect { get; set; }

    public string? UserName { get; set; }

    public string? Password { get; set; }

    public string From { get; set; } = string.Empty;

    /// <summary>Recipients, comma or semicolon separated.</summary>
    public string To { get; set; } = string.Empty;

    /// <summary>The legacy mailer accepted any server certificate. Off by default; switch on only for a known self-signed server.</summary>
    public bool AcceptAnyServerCertificate { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Enabled)
        {
            yield break;
        }

        if (string.IsNullOrWhiteSpace(Host))
        {
            yield return new ValidationResult("Smtp:Host is required when Smtp:Enabled is true.", [nameof(Host)]);
        }

        if (string.IsNullOrWhiteSpace(From))
        {
            yield return new ValidationResult("Smtp:From is required when Smtp:Enabled is true.", [nameof(From)]);
        }

        if (string.IsNullOrWhiteSpace(To))
        {
            yield return new ValidationResult("Smtp:To is required when Smtp:Enabled is true.", [nameof(To)]);
        }
    }
}
