using System.Net;
using Microsoft.Extensions.Options;
using Shipper.Application.Freight;
using Shipper.Application.Install;
using Shipper.Application.Products;
using Shipper.Application.Rates;
using Shipper.Application.Shipments;

namespace Shipper.Tests.Fakes;

public sealed class FakeFreight : IFreightRateService
{
    public List<FreightRateRequest> Received { get; } = [];

    public FreightRateResult Result { get; set; } = new FreightRateResult.Quoted("Q-1", "usd", []);

    public Task<FreightRateResult> GetRatesAsync(FreightRateRequest request, CancellationToken cancellationToken)
    {
        Received.Add(request);
        return Task.FromResult(Result);
    }

    public static FreightQuote Quote(
        string scac,
        string level,
        float cost,
        float transitDays = 4,
        int? carrierId = 9,
        string? carrierName = "Carrier Inc.",
        string? description = null) =>
        new(scac, carrierId, carrierName, level, description ?? level + " service", cost, transitDays);
}

public sealed class InMemoryBoxCatalog : IBoxCatalog
{
    public Dictionary<string, CatalogProduct> Products { get; } = [];

    public List<IReadOnlyCollection<string>> Asked { get; } = [];

    public void Add(string sku, string? category, bool needsAssembly, params CatalogBox[] boxes) =>
        Products[sku] = new CatalogProduct(sku, category, boxes, needsAssembly);

    public Task<IReadOnlyList<CatalogProduct>> FindAsync(IReadOnlyCollection<string> skus, CancellationToken cancellationToken)
    {
        Asked.Add(skus);
        IReadOnlyList<CatalogProduct> found = [.. Products.Values.Where(p => skus.Contains(p.Sku))];
        return Task.FromResult(found);
    }
}

public sealed class InMemoryStoreProducts : IStoreProductCatalog
{
    public Dictionary<string, List<StoredProduct>> Files { get; } = [];

    public void Add(string store, params StoredProduct[] products) => Files[store] = [.. products];

    public Task<IReadOnlyList<StoredProduct>> GetAsync(StoreHash store, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<StoredProduct>>(Files.TryGetValue(store.Value, out var list) ? list : []);

    public Task SaveAsync(StoreHash store, IReadOnlyList<StoredProduct> products, CancellationToken cancellationToken)
    {
        Files[store.Value] = [.. products];
        return Task.CompletedTask;
    }

    public static StoredProduct Product(string sku, int id = 1, string? name = null) =>
        new(id, sku, name ?? "Boat " + sku, "1000.00", 500, 96, 125, 35, 800f, "", null);
}

public sealed class InMemoryInstallations : IInstallationStore
{
    public Dictionary<string, Installation> Saved { get; } = [];

    public List<string> Removed { get; } = [];

    public Task SaveAsync(Installation installation, CancellationToken cancellationToken)
    {
        Saved[installation.Store.Value] = installation;
        return Task.CompletedTask;
    }

    public Task<Installation?> FindAsync(StoreHash store, CancellationToken cancellationToken) =>
        Task.FromResult(Saved.GetValueOrDefault(store.Value));

    public Task RemoveAsync(StoreHash store, CancellationToken cancellationToken)
    {
        Saved.Remove(store.Value);
        Removed.Add(store.Value);
        return Task.CompletedTask;
    }
}

public sealed class RecordingCarrier : ICarrierConnector
{
    public bool Accepts { get; set; } = true;

    public List<(string Store, string Token, string Carrier)> Calls { get; } = [];

    public Task<bool> ConnectAsync(StoreHash store, string accessToken, string carrierCode, CancellationToken cancellationToken)
    {
        Calls.Add((store.Value, accessToken, carrierCode));
        return Task.FromResult(Accepts);
    }
}

public sealed class FakeStoreCatalog : IBigCommerceCatalog
{
    public Dictionary<string, StoredProduct> Products { get; } = new(StringComparer.OrdinalIgnoreCase);

    public List<string> Tokens { get; } = [];

    public Task<StoredProduct?> FindBySkuAsync(StoreHash store, string accessToken, string sku, CancellationToken cancellationToken)
    {
        Tokens.Add(accessToken);
        return Task.FromResult(Products.GetValueOrDefault(sku));
    }
}

public sealed class FakeOAuth : IBigCommerceOAuthClient
{
    public const string ClientId = "test-client";

    public Func<OAuthCallback, OAuthGrant?> Respond { get; set; } =
        callback => new OAuthGrant(ClientId, "token-" + callback.Code, callback.Context, "42", "owner@example.com");

    public List<OAuthCallback> Received { get; } = [];

    public Task<OAuthGrant?> ExchangeCodeAsync(OAuthCallback callback, CancellationToken cancellationToken)
    {
        Received.Add(callback);
        return Task.FromResult(Respond(callback));
    }
}

public sealed class Zones(params string[] zips) : ILocalDeliveryZones
{
    public bool Contains(string zip) => zips.Contains(zip);
}

/// <summary>An HttpMessageHandler that records requests and answers from a function.</summary>
public sealed class StubHandler(Func<HttpRequestMessage, string, HttpResponseMessage> respond) : HttpMessageHandler
{
    public List<(HttpRequestMessage Request, string Body)> Requests { get; } = [];

    public static HttpResponseMessage Json(string body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json") };

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        Requests.Add((request, body));
        return respond(request, body);
    }
}

public static class Opt
{
    public static IOptions<T> Of<T>(T value)
        where T : class => Microsoft.Extensions.Options.Options.Create(value);
}
