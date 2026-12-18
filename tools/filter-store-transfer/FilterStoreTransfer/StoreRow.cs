namespace FilterStoreTransfer;

/// <summary>One store record, the same columns on both sides (FilterAppSettingsBigCommerce and filters.store).</summary>
internal sealed record StoreRow(
    Guid SettingsId, string? StoreId, string? Name, string? Domain, string? ClientId, string? AccessToken,
    string? WebDavUser, string? WebDavToken, string? WebDavPath, bool DontLoadProductsFromSubCats, bool DontAddCatsToFilter,
    string? Logins, string? FilterList, string? UserId, string? UserEmail, string? CurrentStatus, DateTime? LastSync,
    string? SkipCategories, bool LegacyFiles, string? LastRunReport)
{
    /// <summary>The record's key across the two databases: the store, or the record id for a record without a store.</summary>
    public string Key => StoreId ?? "id:" + SettingsId.ToString("D");

    /// <summary>
    /// Whether the columns the transfer copies on an existing record differ. The generator's run columns (status, report, last sync)
    /// are left out: once the new service runs, PostgreSQL has the newer values.
    /// </summary>
    public bool CopiedColumnsDiffer(StoreRow other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return this with { SettingsId = other.SettingsId, CurrentStatus = other.CurrentStatus, LastSync = other.LastSync, LastRunReport = other.LastRunReport }
            != other;
    }
}
