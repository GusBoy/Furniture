using Microsoft.Data.SqlClient;

namespace FilterApp.Infrastructure.Storage;

/// <summary>Opens connections with the "FilterApp" connection string (legacy key: AshleySql). Pooling does the rest.</summary>
public sealed class SqlConnectionFactory(string connectionString)
{
    public async Task<SqlConnection> OpenAsync(CancellationToken cancellationToken)
    {
        var connection = new SqlConnection(connectionString);
        try
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }
}
