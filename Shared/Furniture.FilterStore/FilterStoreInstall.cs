namespace Furniture.FilterStore;

/// <summary>What an install callback brings: the store, the app's credentials and who installed it.</summary>
public sealed record FilterStoreInstall(string StoreId, string ClientId, string AccessToken, string? UserId, string? UserEmail)
{
    public string Name { get; init; } = string.Empty;
    public string Domain { get; init; } = string.Empty;
    public string WebDavPath { get; init; } = string.Empty;
    public string WebDavToken { get; init; } = string.Empty;
    public string WebDavUser { get; init; } = string.Empty;
}

/// <summary>What an install did with the store record (the values of FurnitureDatabase.FilterAppUpsertResult).</summary>
public enum FilterStoreInstallResult
{
    Inserted = 0,
    TokenChanged = 1,
    Unchanged = 2,
}
