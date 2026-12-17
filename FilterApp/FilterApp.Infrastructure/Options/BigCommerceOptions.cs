using System.ComponentModel.DataAnnotations;

namespace FilterApp.Infrastructure.Options;

/// <summary>
/// The BigCommerce app ("BigCommerce" section). Legacy Web.config keys: BigCommerceAppId → ClientId,
/// BigCommerceAppSecretId → ClientSecret (a secret: user-secrets or environment, never appsettings.json), RedirectUri.
/// </summary>
public sealed class BigCommerceOptions
{
    public const string Section = "BigCommerce";

    [Required]
    public string ClientId { get; set; } = string.Empty;

    [Required]
    public string ClientSecret { get; set; } = string.Empty;

    [Required]
    [Url]
    public string RedirectUri { get; set; } = string.Empty;

    [Required]
    [Url]
    public string TokenEndpoint { get; set; } = "https://login.bigcommerce.com/oauth2/token";

    /// <summary>Timeout of one BigCommerce API call (the legacy client used 30 s).</summary>
    [Range(1, 300)]
    public int ApiTimeoutSeconds { get; set; } = 30;
}
