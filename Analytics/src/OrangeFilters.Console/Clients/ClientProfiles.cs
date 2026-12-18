using System.Globalization;
using Npgsql;
using NpgsqlTypes;
using OrangeFilters.ConsoleApp.Accounts;

namespace OrangeFilters.ConsoleApp.Clients;

/// <summary>What Gus types about a client: a blank field is kept as "not known".</summary>
public sealed record ClientProfileInput(string? Plan, decimal? MonthlyPrice, string? UninstallReason);

/// <summary>
/// Gus's profile of a client (task 5.7): the plan, what the client pays a month and why they uninstalled. Typed in the card until
/// billing data and an uninstall survey can fill it. A save and its line in analytics.audit_log are one statement; the log keeps the
/// plan and the price, and only whether a reason was given.
/// </summary>
public sealed class ClientProfiles(ConsoleDataSource db, TimeProvider time)
{
    public const int MaxPlan = 60;

    public const int MaxReason = 500;

    public const decimal MaxPrice = 99_999_999.99m;

    /// <summary>Reads the form; false when the plan or reason is too long or the price is not a number from 0 to <see cref="MaxPrice"/>.</summary>
    public static bool TryParse(string? plan, string? price, string? reason, out ClientProfileInput input)
    {
        input = new ClientProfileInput(null, null, null);
        var p = Blank(plan);
        var r = Blank(reason);
        if (p is { Length: > MaxPlan } || r is { Length: > MaxReason }) return false;
        decimal? amount = null;
        if (Blank(price) is { } text)
        {
            if (!decimal.TryParse(text.Replace(',', '.').Replace(" ", "", StringComparison.Ordinal), NumberStyles.Number, CultureInfo.InvariantCulture, out var value)
                || value is < 0 or > MaxPrice)
                return false;
            amount = Math.Round(value, 2, MidpointRounding.AwayFromZero);
        }

        input = new ClientProfileInput(p, amount, r);
        return true;
    }

    /// <summary>Saves the profile over the one before; false if the store is unknown.</summary>
    public async Task<bool> SaveAsync(int storeId, string actor, ClientProfileInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        await using var cmd = db.Source.CreateCommand("""
            WITH s AS (SELECT store_id FROM analytics.store WHERE store_id = @store),
                 p AS (INSERT INTO analytics.client_profile AS c (store_id, plan, monthly_price, uninstall_reason, updated_by, updated_at)
                       SELECT store_id, @plan, @price, @reason, @actor, @at FROM s
                       ON CONFLICT (store_id) DO UPDATE SET plan = EXCLUDED.plan, monthly_price = EXCLUDED.monthly_price,
                         uninstall_reason = EXCLUDED.uninstall_reason, updated_by = EXCLUDED.updated_by, updated_at = EXCLUDED.updated_at
                       RETURNING c.store_id)
            INSERT INTO analytics.audit_log (actor, action, store_id, details)
            SELECT @actor, 'client_profile_saved', p.store_id,
                   jsonb_build_object('plan', @plan, 'monthly_price', @price, 'reason_given', @reason IS NOT NULL) FROM p
            """);
        cmd.Parameters.AddWithValue("store", storeId);
        cmd.Parameters.AddWithValue("actor", actor);
        cmd.Parameters.AddWithValue("at", time.GetUtcNow());
        cmd.Parameters.Add(new NpgsqlParameter("plan", NpgsqlDbType.Text) { Value = (object?)input.Plan ?? DBNull.Value });
        cmd.Parameters.Add(new NpgsqlParameter("price", NpgsqlDbType.Numeric) { Value = (object?)input.MonthlyPrice ?? DBNull.Value });
        cmd.Parameters.Add(new NpgsqlParameter("reason", NpgsqlDbType.Text) { Value = (object?)input.UninstallReason ?? DBNull.Value });
        return await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false) > 0;
    }

    private static string? Blank(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
