namespace FurnitureWorker.Application.Work;

/// <summary>
/// A store in the Work API's answers: the legacy FurnitureCommon.DomainsInfo, same property names and order, so the JSON
/// the client admin reads is unchanged.
/// </summary>
public sealed record DomainInfo(
    string? Name, string? Domain, string? StoreID, string? WebDavPath, bool DontLoadProductsFromSubCats,
    bool DontAddCatsToFilter, string? Status, string? LastUpdated);
