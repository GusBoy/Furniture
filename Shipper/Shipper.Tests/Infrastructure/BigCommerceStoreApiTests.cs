using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Shipper.Application.Shipments;
using Shipper.Infrastructure.BigCommerce;
using Shipper.Tests.Fakes;

namespace Shipper.Tests.Infrastructure;

public sealed class BigCommerceStoreApiTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly StoreHash Store = StoreHash.Parse("abc123");

    private static (BigCommerceStoreApi Api, StubHandler Handler) Api(Func<HttpRequestMessage, string, HttpResponseMessage> respond)
    {
        var handler = new StubHandler(respond);
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://api.example.test/stores/") };
        return (new BigCommerceStoreApi(http, NullLogger<BigCommerceStoreApi>.Instance), handler);
    }

    [Fact]
    public async Task The_carrier_is_connected_with_the_legacy_body()
    {
        var (api, handler) = Api((_, _) => new HttpResponseMessage(HttpStatusCode.NoContent));

        Assert.True(await api.ConnectAsync(Store, "token-1", "101", Ct));

        var (sent, body) = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, sent.Method);
        Assert.Equal("https://api.example.test/stores/abc123/v2/shipping/carrier/connection", sent.RequestUri!.ToString());
        Assert.Equal("token-1", sent.Headers.GetValues("X-Auth-Token").Single());
        Assert.Equal("{\"carrier_id\":\"carrier_101\",\"connection\":{}}", body);
    }

    [Fact]
    public async Task A_refused_connection_is_reported()
    {
        var (api, _) = Api((_, _) => StubHandler.Json("{\"title\":\"no\"}", HttpStatusCode.BadRequest));

        Assert.False(await api.ConnectAsync(Store, "token-1", "101", Ct));
    }

    [Fact]
    public async Task A_product_is_found_by_its_exact_sku_and_its_sizes_rounded()
    {
        var (api, handler) = Api((_, _) => StubHandler.Json("""
            {"data":[
              {"id":10,"name":"Other","sku":"B1-X","price":1,"weight":1,"width":1,"depth":1,"height":1},
              {"id":11,"name":"Bay boat","sku":"b1/2","price":1000.5,"weight":500.256,"width":96.004,"depth":125,"height":35.557,
               "cost_price":800,"upc":"012","custom_url":{"url":"/bay-boat/","is_customized":true}}]}
            """));

        var product = await api.FindBySkuAsync(Store, "token-1", "B1/2", Ct);

        var (sent, _) = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, sent.Method);
        Assert.Equal("https://api.example.test/stores/abc123/v3/catalog/products?sku=B1%2F2", sent.RequestUri!.AbsoluteUri);
        Assert.Equal("token-1", sent.Headers.GetValues("X-Auth-Token").Single());
        Assert.Equal(new StoredProduct(11, "b1/2", "Bay boat", "1000.5", 500.26, 96, 125, 35.56, 800f, "012", new StoredProductUrl("/bay-boat/", true)), product);
    }

    [Fact]
    public async Task A_missing_product_is_null()
    {
        var (api, _) = Api((_, _) => StubHandler.Json("{\"data\":[]}"));

        Assert.Null(await api.FindBySkuAsync(Store, "token-1", "NOPE", Ct));
    }

    [Fact]
    public async Task A_failing_store_api_throws()
    {
        var (api, _) = Api((_, _) => StubHandler.Json("{}", HttpStatusCode.Unauthorized));

        await Assert.ThrowsAsync<HttpRequestException>(() => api.FindBySkuAsync(Store, "token-1", "B1", Ct));
    }
}
