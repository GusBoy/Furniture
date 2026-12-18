using System.ComponentModel.DataAnnotations;

namespace FilterApp.Infrastructure.Options;

/// <summary>
/// Where the store records are. ConnectionStrings:Filters: PostgreSQL, schema <c>filters</c> (AD-F6), the target; a login in role
/// <c>filters_app</c>. ConnectionStrings:FilterApp (legacy appSettings key AshleySql): SQL Server, only until the cutover. When both
/// are set, PostgreSQL wins. Secrets: user-secrets or environment only.
/// </summary>
public sealed class DatabaseOptions : IValidatableObject
{
    public string PostgresConnectionString { get; set; } = string.Empty;

    public string ConnectionString { get; set; } = string.Empty;

    public bool UsesPostgres => !string.IsNullOrWhiteSpace(PostgresConnectionString);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!UsesPostgres && string.IsNullOrWhiteSpace(ConnectionString))
        {
            yield return new ValidationResult(
                "Set ConnectionStrings:Filters (PostgreSQL, schema filters) or, until the cutover, ConnectionStrings:FilterApp (SQL Server).",
                [nameof(PostgresConnectionString), nameof(ConnectionString)]);
        }
    }
}
