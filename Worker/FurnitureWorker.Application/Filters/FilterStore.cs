namespace FurnitureWorker.Application.Filters;

/// <summary>A store of the filter app (the legacy BigcommerceSetting, only what the Work API reads).</summary>
public sealed record FilterStore(
    string StoreId, string? Name, string? Domain, string? WebDavPath, string? Logins, bool DontAddCatsToFilter,
    bool DontLoadProductsFromSubCats);
