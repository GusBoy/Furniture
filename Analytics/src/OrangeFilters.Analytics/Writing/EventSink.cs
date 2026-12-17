using Npgsql;
using NpgsqlTypes;

namespace OrangeFilters.Analytics.Writing;

/// <summary>Where the writer puts events. The real one is PostgreSQL binary COPY; tests may use another.</summary>
public interface IEventSink
{
    Task WriteAsync(IReadOnlyList<EventRow> rows, CancellationToken cancellationToken);
}

/// <summary>Binary COPY into analytics.event (design, decision 5): the parent table routes each row to its month's partition.</summary>
public sealed class PostgresEventSink(NpgsqlDataSource dataSource) : IEventSink
{
    private const string Copy = """
        COPY analytics.event (store_id, received_at, client_at, visitor_id, session_id, page_view_id, seq, name, page_type, category_id,
          facet, value, after_count, product_id, position, device, client_version, props) FROM STDIN (FORMAT BINARY)
        """;

    public async Task WriteAsync(IReadOnlyList<EventRow> rows, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rows);
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var import = await connection.BeginBinaryImportAsync(Copy, cancellationToken).ConfigureAwait(false);
        foreach (var r in rows)
        {
            await import.StartRowAsync(cancellationToken).ConfigureAwait(false);
            await import.WriteAsync(r.StoreId, NpgsqlDbType.Integer, cancellationToken).ConfigureAwait(false);
            await import.WriteAsync(r.ReceivedAt, NpgsqlDbType.TimestampTz, cancellationToken).ConfigureAwait(false);
            await WriteNullable(import, r.ClientAt, NpgsqlDbType.TimestampTz, cancellationToken).ConfigureAwait(false);
            await WriteNullable(import, r.VisitorId, NpgsqlDbType.Uuid, cancellationToken).ConfigureAwait(false);
            await WriteNullable(import, r.SessionId, NpgsqlDbType.Uuid, cancellationToken).ConfigureAwait(false);
            await import.WriteAsync(r.PageViewId, NpgsqlDbType.Uuid, cancellationToken).ConfigureAwait(false);
            await import.WriteAsync(r.Seq, NpgsqlDbType.Integer, cancellationToken).ConfigureAwait(false);
            await import.WriteAsync(r.Name, NpgsqlDbType.Text, cancellationToken).ConfigureAwait(false);
            await import.WriteAsync(r.PageType, NpgsqlDbType.Smallint, cancellationToken).ConfigureAwait(false);
            await WriteNullable(import, r.CategoryId, NpgsqlDbType.Integer, cancellationToken).ConfigureAwait(false);
            await WriteText(import, r.Facet, cancellationToken).ConfigureAwait(false);
            await WriteText(import, r.Value, cancellationToken).ConfigureAwait(false);
            await WriteNullable(import, r.AfterCount, NpgsqlDbType.Integer, cancellationToken).ConfigureAwait(false);
            await WriteNullable(import, r.ProductId, NpgsqlDbType.Integer, cancellationToken).ConfigureAwait(false);
            await WriteNullable(import, r.Position, NpgsqlDbType.Integer, cancellationToken).ConfigureAwait(false);
            await import.WriteAsync(r.Device, NpgsqlDbType.Smallint, cancellationToken).ConfigureAwait(false);
            await import.WriteAsync(r.ClientVersion, NpgsqlDbType.Text, cancellationToken).ConfigureAwait(false);
            await import.WriteAsync(r.Props, NpgsqlDbType.Jsonb, cancellationToken).ConfigureAwait(false);
        }
        await import.CompleteAsync(cancellationToken).ConfigureAwait(false);
    }

    private static Task WriteNullable<T>(NpgsqlBinaryImporter import, T? value, NpgsqlDbType type, CancellationToken ct) where T : struct =>
        value is { } v ? import.WriteAsync(v, type, ct) : import.WriteNullAsync(ct);

    private static Task WriteText(NpgsqlBinaryImporter import, string? value, CancellationToken ct) =>
        value is null ? import.WriteNullAsync(ct) : import.WriteAsync(value, NpgsqlDbType.Text, ct);
}
