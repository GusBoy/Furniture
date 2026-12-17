using Microsoft.Extensions.Logging;
using Shipper.Application.Install;
using Shipper.Application.Products;
using Shipper.Application.Shipments;

namespace Shipper.Infrastructure.BigCommerce;

/// <summary>The two store API calls the app makes, with the store's token in X-Auth-Token.</summary>
public sealed partial class BigCommerceStoreApi(HttpClient http, ILogger<BigCommerceStoreApi> logger) : ICarrierConnector, IBigCommerceCatalog
{
    public Task<bool> ConnectAsync(StoreHash store, string accessToken, string carrierCode, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<StoredProduct?> FindBySkuAsync(StoreHash store, string accessToken, string sku, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
