using System.ComponentModel.DataAnnotations;

namespace FilterApp.Infrastructure.Options;

/// <summary>ConnectionStrings:FilterApp (legacy appSettings key AshleySql). A secret: user-secrets or environment only.</summary>
public sealed class DatabaseOptions
{
    [Required]
    public string ConnectionString { get; set; } = string.Empty;
}
