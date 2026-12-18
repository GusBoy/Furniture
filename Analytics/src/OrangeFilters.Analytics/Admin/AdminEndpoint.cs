using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using NpgsqlTypes;
using OrangeFilters.Analytics.Stores;

namespace OrangeFilters.Analytics.Admin;

/// <summary>
/// POST /a (design, decisions 8 and 23): one admin event from FilterAppWeb, with the server key in <c>Authorization: Bearer</c>.
/// Unlike /e the caller is our own server, so the answer says what went wrong: 401 wrong key, 400 wrong request (with the reason),
/// 404 unknown store, 409 the ingest key belongs to another store, 204 written. The store row, the event and the settings history
/// are written in one transaction; after a store change the list of stores is read again, so /e knows it at once.
/// </summary>
public sealed partial class AdminEndpoint(NpgsqlDataSource dataSource, StoreDirectory stores, TimeProvider clock, IOptions<AnalyticsOptions> options,
    ILogger<AdminEndpoint> logger)
{
    public const int MaxBodyBytes = 256 * 1024;

    private readonly byte[] _serverKey = Encoding.UTF8.GetBytes(options.Value.AdminKey ?? "");
    private readonly byte[] _hashKey = Encoding.UTF8.GetBytes(options.Value.UserHashKey ?? "");

    /// <summary>/a is served only with both keys configured (environment, AD-7); none is built into the code.</summary>
    public static bool IsConfigured(AnalyticsOptions options) =>
        options is { AdminKey.Length: >= 16, UserHashKey.Length: >= 16 };

    public async Task<IResult> HandleAsync(HttpContext http)
    {
        ArgumentNullException.ThrowIfNull(http);
        if (!Authorized(http.Request.Headers.Authorization.ToString())) return Results.StatusCode(StatusCodes.Status401Unauthorized);

        var size = http.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (size is { IsReadOnly: false }) size.MaxRequestBodySize = MaxBodyBytes;
        byte[] body;
        try
        {
            using var buffer = new MemoryStream();
            await http.Request.Body.CopyToAsync(buffer, http.RequestAborted).ConfigureAwait(false);
            body = buffer.ToArray();
        }
        catch (BadHttpRequestException)
        {
            return Results.BadRequest("size");
        }

        var parsed = AdminParse.Parse(body);
        if (parsed.Request is not { } request) return Results.BadRequest(parsed.Error);

        try
        {
            var outcome = await WriteAsync(request, http.RequestAborted).ConfigureAwait(false);
            if (outcome == Outcome.StoreChanged) await stores.RefreshAsync(http.RequestAborted).ConfigureAwait(false);
            return outcome == Outcome.UnknownStore ? Results.NotFound("store") : Results.NoContent();
        }
        catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return Results.Conflict("key");
        }
        catch (NpgsqlException e)
        {
            LogWriteFailed(logger, request.Name, e);
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
    }

    private bool Authorized(string header)
    {
        const string scheme = "Bearer ";
        if (!header.StartsWith(scheme, StringComparison.Ordinal)) return false;
        var given = Encoding.UTF8.GetBytes(header[scheme.Length..].Trim());
        return _serverKey.Length > 0 && CryptographicOperations.FixedTimeEquals(given, _serverKey);
    }

    private enum Outcome { Written, StoreChanged, UnknownStore }

    private async Task<Outcome> WriteAsync(AdminRequest request, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        await using var connection = await dataSource.OpenConnectionAsync(ct).ConfigureAwait(false);
        await using var tx = await connection.BeginTransactionAsync(ct).ConfigureAwait(false);

        int? storeId;
        var storeChanged = false;
        if (request.Name == "app_uninstalled")
        {
            storeId = await ScalarAsync(connection, tx, """
                UPDATE analytics.store SET uninstalled_at = COALESCE(uninstalled_at, @now) WHERE store_hash = @hash RETURNING store_id
                """, ct, ("hash", request.StoreHash), ("now", now)).ConfigureAwait(false);
            storeChanged = storeId is not null;
        }
        else if (request.Store is { } info)
        {
            // a new store gets the admin's key, or a random one while the admin has none (mode off: nothing is collected anyway)
            storeId = await ScalarAsync(connection, tx, """
                INSERT INTO analytics.store AS s (domain, store_hash, ingest_key, mode, sample_rate)
                VALUES (@domain, @hash, COALESCE(@key, 'none-' || md5(random()::text)), COALESCE(@mode, 'off'), COALESCE(@sample, 1))
                ON CONFLICT (store_hash) DO UPDATE SET
                  domain = EXCLUDED.domain,
                  ingest_key = COALESCE(@key, s.ingest_key),
                  mode = COALESCE(@mode, s.mode),
                  sample_rate = COALESCE(@sample, s.sample_rate),
                  uninstalled_at = CASE WHEN @installed THEN NULL ELSE s.uninstalled_at END
                RETURNING store_id
                """, ct, ("domain", info.Domain), ("hash", request.StoreHash), ("key", info.Key), ("mode", info.Mode),
                ("sample", info.Sample is { } s ? (float)s : null), ("installed", request.Name == "app_installed")).ConfigureAwait(false);
            storeChanged = true;
        }
        else
        {
            storeId = await ScalarAsync(connection, tx, "SELECT store_id FROM analytics.store WHERE store_hash = @hash", ct,
                ("hash", request.StoreHash)).ConfigureAwait(false);
        }

        if (storeId is not { } id)
        {
            // an uninstall of a store the ingest never knew is nothing to do
            return request.Name == "app_uninstalled" ? Outcome.Written : Outcome.UnknownStore;
        }

        var userHash = request.User is { } user ? UserHash.Of(_hashKey, request.StoreHash, user) : null;
        var props = request.Props;
        JsonObject? before = null, after = null;
        IReadOnlyList<string> changed = [];
        if (request.Name == "settings_saved")
        {
            before = request.Before is { } b ? SettingsSnapshot.Clean(b) : null;
            after = SettingsSnapshot.Clean(request.After!);
            changed = SettingsSnapshot.Changed(before, after);
            props = SettingsSnapshot.Summary(after);
            props["changed"] = new JsonArray([.. changed.Select(c => (JsonNode)c)]);
        }

        // a catalog report is the feed generator's, not an action in the admin: it goes to analytics.catalog only
        if (request.Catalog is null)
        {
            await using var insert = new NpgsqlCommand("""
                INSERT INTO analytics.admin_event (store_id, user_hash, at, name, props) VALUES (@store, @user, @at, @name, @props)
                """, connection, tx);
            insert.Parameters.AddWithValue("store", id);
            insert.Parameters.AddWithValue("user", (object?)userHash ?? DBNull.Value);
            insert.Parameters.AddWithValue("at", now);
            insert.Parameters.AddWithValue("name", request.Name);
            insert.Parameters.Add(new NpgsqlParameter("props", NpgsqlDbType.Jsonb) { Value = props.ToJsonString() });
            await insert.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }

        if (after is not null)
        {
            await using var history = new NpgsqlCommand("""
                INSERT INTO analytics.settings_history (store_id, user_hash, at, before, after, changed) VALUES (@store, @user, @at, @before, @after, @changed)
                """, connection, tx);
            history.Parameters.AddWithValue("store", id);
            history.Parameters.AddWithValue("user", (object?)userHash ?? DBNull.Value);
            history.Parameters.AddWithValue("at", now);
            history.Parameters.Add(new NpgsqlParameter("before", NpgsqlDbType.Jsonb) { Value = (object?)before?.ToJsonString() ?? DBNull.Value });
            history.Parameters.Add(new NpgsqlParameter("after", NpgsqlDbType.Jsonb) { Value = after.ToJsonString() });
            history.Parameters.AddWithValue("changed", changed.ToArray());
            await history.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }

        if (request.Catalog is { } catalog) await WriteCatalogAsync(connection, tx, id, catalog, now, ct).ConfigureAwait(false);

        await tx.CommitAsync(ct).ConfigureAwait(false);
        return storeChanged ? Outcome.StoreChanged : Outcome.Written;
    }

    /// <summary>
    /// The catalog report replaces the store's counts: every reported category gets its name and count, a category that is no longer
    /// reported keeps its name (older reports show it) with no count, and analytics.catalog holds the store's size.
    /// </summary>
    private static async Task WriteCatalogAsync(NpgsqlConnection connection, NpgsqlTransaction tx, int storeId, AdminCatalog catalog, DateTimeOffset now,
        CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand("""
            UPDATE analytics.category SET products = NULL, updated_at = @at
            WHERE store_id = @store AND products IS NOT NULL AND NOT (category_id = ANY(@ids));
            INSERT INTO analytics.category AS c (store_id, category_id, name, products, updated_at)
            SELECT @store, r.id, r.name, r.products, @at FROM unnest(@ids, @names, @counts) AS r (id, name, products)
            ON CONFLICT (store_id, category_id) DO UPDATE SET name = EXCLUDED.name, products = EXCLUDED.products, updated_at = EXCLUDED.updated_at;
            INSERT INTO analytics.catalog (store_id, products, categories, reported_at) VALUES (@store, @products, @categories, @at)
            ON CONFLICT (store_id) DO UPDATE SET products = EXCLUDED.products, categories = EXCLUDED.categories, reported_at = EXCLUDED.reported_at;
            """, connection, tx);
        cmd.Parameters.AddWithValue("store", storeId);
        cmd.Parameters.AddWithValue("at", now);
        cmd.Parameters.AddWithValue("ids", catalog.Categories.Select(c => c.Id).ToArray());
        cmd.Parameters.AddWithValue("names", catalog.Categories.Select(c => c.Name).ToArray());
        cmd.Parameters.AddWithValue("counts", catalog.Categories.Select(c => c.Products).ToArray());
        cmd.Parameters.AddWithValue("products", catalog.Products);
        cmd.Parameters.AddWithValue("categories", catalog.Categories.Count);
        await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    private static async Task<int?> ScalarAsync(NpgsqlConnection connection, NpgsqlTransaction tx, string sql, CancellationToken ct,
        params (string Name, object? Value)[] parameters)
    {
        await using var cmd = new NpgsqlCommand(sql, connection, tx);
        foreach (var (name, value) in parameters) cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false) is int id ? id : null;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not write the admin event {Name}")]
    private static partial void LogWriteFailed(ILogger logger, string name, Exception e);
}
