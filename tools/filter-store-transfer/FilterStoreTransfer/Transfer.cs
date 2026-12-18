using Npgsql;

namespace FilterStoreTransfer;

/// <summary>The whole run: read both sides, plan, report, and with <c>--apply</c> write. Never prints a connection string or a token.</summary>
internal static class Transfer
{
    public const string SqlServerSetting = "ConnectionStrings__FilterAppSqlServer";
    public const string PostgresSetting = "ConnectionStrings__FiltersOwner";

    public static async Task<int> RunAsync(
        string[] args, Func<string, string?> environment, TextWriter output, TextWriter error, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        var unknown = args.Where(a => a is not ("--apply" or "--delete-missing")).ToList();
        if (unknown.Count > 0)
        {
            await error.WriteLineAsync("Unknown option(s): " + string.Join(" ", unknown) + ". Options: --apply, --delete-missing.").ConfigureAwait(false);
            return 2;
        }

        var sqlServer = environment(SqlServerSetting);
        var postgres = environment(PostgresSetting);
        if (string.IsNullOrWhiteSpace(sqlServer) || string.IsNullOrWhiteSpace(postgres))
        {
            await error.WriteLineAsync("Set " + SqlServerSetting + " (read access is enough) and " + PostgresSetting +
                " (owner of schema filters) in the environment.").ConfigureAwait(false);
            return 2;
        }

        var apply = args.Contains("--apply");
        var deleteMissing = args.Contains("--delete-missing");
        try
        {
            var (source, total) = await SqlServerSource.ReadAsync(sqlServer, cancellationToken).ConfigureAwait(false);
            await using var dataSource = NpgsqlDataSource.Create(postgres);
            var target = await PostgresTarget.ReadAsync(dataSource, cancellationToken).ConfigureAwait(false);
            var plan = TransferPlan.Create(source, target, deleteMissing, total);

            await output.WriteLineAsync(Report(plan, source.Count, target.Count, apply)).ConfigureAwait(false);
            if (apply && !plan.IsEmpty)
            {
                await PostgresTarget.ApplyAsync(dataSource, plan, cancellationToken).ConfigureAwait(false);
                await output.WriteLineAsync("Applied.").ConfigureAwait(false);
            }
            else if (!apply && !plan.IsEmpty)
            {
                await output.WriteLineAsync("Dry run: nothing was written. Run again with --apply to write.").ConfigureAwait(false);
            }

            return 0;
        }
        catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException or NpgsqlException or InvalidOperationException)
        {
            await error.WriteLineAsync("Transfer failed: " + ex.Message).ConfigureAwait(false);
            return 1;
        }
    }

    internal static string Report(TransferPlan plan, int sourceStores, int targetRecords, bool apply)
    {
        var lines = new List<string>
        {
            "SQL Server: " + sourceStores + " store record(s)" + (plan.SkippedDuplicates > 0
                ? ", " + plan.SkippedDuplicates + " older duplicate row(s) left out (the generator never used them)" : string.Empty) + ".",
            "PostgreSQL: " + targetRecords + " record(s) before this run.",
            (apply ? "Inserted: " : "To insert: ") + plan.Insert.Count + Stores(plan.Insert),
            (apply ? "Updated: " : "To update: ") + plan.Update.Count + Stores(plan.Update),
            "Unchanged: " + plan.Unchanged,
        };
        if (plan.Delete.Count > 0)
        {
            lines.Add((apply ? "Deleted: " : "To delete: ") + plan.Delete.Count + Stores(plan.Delete));
        }

        return string.Join(Environment.NewLine, lines);
    }

    // Store hashes and record ids only: no token, no WebDAV credential, no e-mail.
    private static string Stores(IReadOnlyList<StoreRow> rows) =>
        rows.Count == 0 ? string.Empty : " (" + string.Join(", ", rows.Take(20).Select(r => r.Key)) + (rows.Count > 20 ? ", ..." : string.Empty) + ")";
}
