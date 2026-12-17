using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shipper.Application.Shipments;
using Shipper.Infrastructure.Options;
using Shipper.Infrastructure.Storage;

namespace Shipper.Infrastructure.Catalog;

/// <summary>The furniture service's cached boxes (POST {BaseUrl}/api/Work/GetBoxes), as the legacy GetCachedAllDTO.</summary>
public sealed partial class FurnitureServiceBoxCatalog(
    HttpClient http,
    IOptions<CatalogServiceOptions> options,
    ILogger<FurnitureServiceBoxCatalog> logger) : IBoxCatalog
{
    public Task<IReadOnlyList<CatalogProduct>> FindAsync(IReadOnlyCollection<string> skus, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}

/// <summary>The ProductImported table, as the legacy GetSkuBoxesDTO (same columns and JSON test).</summary>
public sealed class SqlBoxCatalog(SqlConnectionFactory connections) : IBoxCatalog
{
    public Task<IReadOnlyList<CatalogProduct>> FindAsync(IReadOnlyCollection<string> skus, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}

/// <summary>The service first; the database when it finds nothing or fails.</summary>
public sealed partial class FallbackBoxCatalog(IBoxCatalog primary, IBoxCatalog fallback, ILogger<FallbackBoxCatalog> logger) : IBoxCatalog
{
    public Task<IReadOnlyList<CatalogProduct>> FindAsync(IReadOnlyCollection<string> skus, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}

/// <summary>One row of the box catalog in the legacy SkuBoxesDTO shape; Boxes is the Algo.Box[] JSON.</summary>
public sealed record CatalogRow(string? ComplexSku, string? Boxes, string? Category, int IsAssembly)
{
    public CatalogProduct? ToProduct() => throw new NotImplementedException();
}
