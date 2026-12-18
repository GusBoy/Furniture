namespace FilterStoreTransfer;

/// <summary>What one transfer run does: new records, changed records, records gone from SQL Server (only with --delete-missing).</summary>
internal sealed record TransferPlan(
    IReadOnlyList<StoreRow> Insert, IReadOnlyList<StoreRow> Update, IReadOnlyList<StoreRow> Delete, int Unchanged, int SkippedDuplicates)
{
    public bool IsEmpty => Insert.Count == 0 && Update.Count == 0 && Delete.Count == 0;

    /// <summary>
    /// Compares the records SQL Server uses (one per store) with PostgreSQL. A new store is copied whole, run columns included. An
    /// existing one gets every column except the generator's run columns. A record PostgreSQL has and SQL Server no longer has
    /// (an uninstall in the old app) is deleted only when <paramref name="deleteMissing"/> is set.
    /// </summary>
    public static TransferPlan Create(IReadOnlyList<StoreRow> source, IReadOnlyList<StoreRow> target, bool deleteMissing, int sourceRowCount)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);
        var existing = target.ToDictionary(r => r.Key, StringComparer.Ordinal);
        var insert = new List<StoreRow>();
        var update = new List<StoreRow>();
        var unchanged = 0;
        foreach (var row in source)
        {
            if (!existing.TryGetValue(row.Key, out var current))
            {
                insert.Add(row);
            }
            else if (row.CopiedColumnsDiffer(current))
            {
                update.Add(row with { SettingsId = current.SettingsId });
            }
            else
            {
                unchanged++;
            }
        }

        var keys = source.Select(r => r.Key).ToHashSet(StringComparer.Ordinal);
        var delete = deleteMissing ? target.Where(r => !keys.Contains(r.Key)).ToList() : [];
        return new TransferPlan(insert, update, delete, unchanged, sourceRowCount - source.Count);
    }
}
