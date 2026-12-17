using System.ComponentModel.DataAnnotations;

namespace Shipper.Infrastructure.Options;

/// <summary>FreightClub's rate API. Legacy keys: FreightClubAppUrl, FreightClubSecretId, MaxTimeForRequestFreightClub, RunMethodFCGetRates.</summary>
public sealed class FreightClubOptions
{
    public const string Section = "FreightClub";

    [Required]
    [Url]
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>The bearer key. A secret: kept out of appsettings.json (user secrets or environment).</summary>
    [Required]
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>The maxTime FreightClub is given to collect carrier quotes, in seconds.</summary>
    [Range(1, 120)]
    public int MaxTimeSeconds { get; set; } = 20;

    /// <summary>True: /Rate/GetRates (several service levels); false: /Rate/GetRate.</summary>
    public bool UseGetRates { get; set; }
}

/// <summary>The furniture box catalog service. Legacy keys: ServiceApiUrl, SecretKeyToRunFurnitureService.</summary>
public sealed class CatalogServiceOptions
{
    public const string Section = "CatalogService";

    /// <summary>Empty: the service is not used and the boxes come from the database alone.</summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>The Client_Id header. A secret.</summary>
    public string ClientId { get; set; } = string.Empty;

    public string Login { get; set; } = "orange5";

    [Range(1, 120)]
    public int TimeoutSeconds { get; set; } = 10;
}

/// <summary>Where the boats site keeps its files (legacy App_Data): Settings-{store}.bin and Products-{store}.bin.</summary>
public sealed class StorageOptions
{
    public const string Section = "Storage";

    /// <summary>Relative paths are resolved against the app folder.</summary>
    public string DataPath { get; set; } = "App_Data";
}

/// <summary>The furniture database (legacy key AshleySql): the install table and the box catalog fallback.</summary>
public sealed class DatabaseOptions
{
    public string ConnectionString { get; set; } = string.Empty;
}

/// <summary>BigCommerce's store API (carrier connection, product lookup).</summary>
public sealed class BigCommerceApiOptions
{
    public const string Section = "BigCommerceApi";

    [Required]
    [Url]
    public string BaseUrl { get; set; } = "https://api.bigcommerce.com/stores/";

    [Range(1, 300)]
    public int TimeoutSeconds { get; set; } = 30;
}
