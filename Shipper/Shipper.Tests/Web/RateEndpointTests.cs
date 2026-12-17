using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Shipper.Application.Freight;
using Shipper.Application.Shipments;
using Shipper.Tests.Fakes;

namespace Shipper.Tests.Web;

/// <summary>The endpoints BigCommerce calls, over HTTP, for both sites.</summary>
public sealed class RateEndpointTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // As BigCommerce sends it: snake_case, numbers as strings, fields the app does not use.
    private const string RateBody = """
        {"base_options":{
          "origin":{"street_1":"1 Warehouse Way","zip":"45001","city":"Origin City","state_iso2":"OH","country_iso2":"US","address_type":"commercial"},
          "destination":{"street_1":"2 Test Street","zip":"10001","city":"Test City","state_iso2":"NY","country_iso2":"US","address_type":"residential"},
          "items":[{"sku":"A1[555","variant_id":"1","product_id":"555","name":"Bed",
                    "length":{"units":"in","value":"30.0000"},"width":{"units":"in","value":"20.0000"},"height":{"units":"in","value":"10.0000"},
                    "weight":{"units":"lb","value":"40.0000"},"discounted_price":{"currency":"USD","amount":"100.00"},
                    "declared_value":{"currency":"USD","amount":"100.00"},"quantity":1}],
          "customer":{"customer_id":77,"customer_groups":[]},
          "store_id":"1000001",
          "request_context":{"reference_values":[]}}}
        """;

    private static async Task<HttpResponseMessage> PostRateAsync(HttpClient client, string body, string? store = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri("/provider/rate", UriKind.Relative))
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        if (store is not null)
        {
            request.Headers.Add("X-Store-Id", store);
        }

        return await client.SendAsync(request, Ct);
    }

    [Fact]
    public async Task Furniture_answers_the_rate_call_in_the_shipping_provider_format()
    {
        using var factory = new ShipperFactory("furniture");
        factory.Boxes.Add("A1", "Bedroom", needsAssembly: false, new CatalogBox(10, 20, 30, 40, 100));
        factory.Freight.Result = new FreightRateResult.Quoted("Q-1", "usd", [FakeFreight.Quote("AAAA", "Threshold", 150.5f)]);
        using var client = factory.CreateClient();

        var response = await PostRateAsync(client, RateBody);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType!.MediaType);
        var json = JsonNode.Parse(await response.Content.ReadAsStringAsync(Ct))!;
        Assert.Equal("Q-1", (string?)json["quote_id"]);
        Assert.Equal("Delivery time starts from the day the goods are shipped.", (string?)json["messages"]![0]!["text"]);
        Assert.Equal("INFO", (string?)json["messages"]![0]!["type"]);
        var carrier = json["carrier_quotes"]![0]!;
        Assert.Equal("BB Shipping", (string?)carrier["carrier_info"]!["display_name"]);
        var quote = carrier["quotes"]![0]!.AsObject();
        Assert.Equal(["code", "rate_id", "display_name", "cost", "transit_time", "dispatch_date"], quote.Select(p => p.Key));
        Assert.Equal("AAAA", (string?)quote["code"]);
        Assert.Equal("USD", (string?)quote["cost"]!["currency"]);
        Assert.Equal(150.5, (double)quote["cost"]!["amount"]!);
        Assert.Equal("BUSINESS_DAYS", (string?)quote["transit_time"]!["units"]);

        Assert.Equal("A1[1]", Assert.Single(Assert.Single(factory.Freight.Received).Boxes!).Sku);
    }

    [Fact]
    public async Task A_body_that_is_not_a_rate_request_gets_an_empty_json_answer()
    {
        using var factory = new ShipperFactory("furniture");
        using var client = factory.CreateClient();

        var response = await PostRateAsync(client, "{not json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal(string.Empty, await response.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task Boats_quote_the_store_named_in_the_header()
    {
        using var factory = new ShipperFactory("boats");
        factory.Products.Add(ShipperFactory.Store, InMemoryStoreProducts.Product("A1[555"));
        factory.Freight.Result = new FreightRateResult.Quoted("Q-2", "usd", [FakeFreight.Quote("AAAA", "CurbsideLiftGate", 100)]);
        using var client = factory.CreateClient();

        var without = await PostRateAsync(client, RateBody);
        var with = await PostRateAsync(client, RateBody, ShipperFactory.Store);

        Assert.Equal(string.Empty, await without.Content.ReadAsStringAsync(Ct));
        var json = JsonNode.Parse(await with.Content.ReadAsStringAsync(Ct))!;
        Assert.Equal("Q-2", (string?)json["quote_id"]);
        Assert.Equal("Boats Shipping", (string?)json["carrier_quotes"]![0]!["carrier_info"]!["display_name"]);
        Assert.Equal("A1[555", Assert.Single(Assert.Single(factory.Freight.Received).Pallets!).Sku);
    }

    [Theory]
    [InlineData("furniture")]
    [InlineData("boats")]
    public async Task The_connection_checks_answer_with_the_legacy_json(string site)
    {
        using var factory = new ShipperFactory(site);
        using var client = factory.CreateClient();

        var options = await client.GetStringAsync(new Uri("/provider/check_connection_options", UriKind.Relative), Ct);
        var connection = await client.PostAsync(new Uri("/provider/connection", UriKind.Relative), null, Ct);

        Assert.True(JsonNode.DeepEquals(
            JsonNode.Parse("""{"valid":true,"messages":[{"text":"adipi","type":"WARNING"},{"text":"nu","type":"WARNING"},{"text":"an","type":"INFO"}]}"""),
            JsonNode.Parse(options)));
        Assert.True(JsonNode.DeepEquals(
            JsonNode.Parse("""{"id":24,"name":"Per Order Test","type":"perorder","settings":{"rate":8.3},"enabled":true,"handling_fees":{"fixed_surcharge":3},"is_fallback":false}"""),
            JsonNode.Parse(await connection.Content.ReadAsStringAsync(Ct))));
    }

    [Fact]
    public async Task Alive_and_health_answer()
    {
        using var factory = new ShipperFactory("furniture");
        using var client = factory.CreateClient();

        var alive = await client.GetAsync(new Uri("/provider/alive", UriKind.Relative), Ct);
        var health = await client.GetAsync(new Uri("/health", UriKind.Relative), Ct);

        Assert.Equal("text/css", alive.Content.Headers.ContentType!.MediaType);
        Assert.Equal("/*!\r\n * alive\r\n */", await alive.Content.ReadAsStringAsync(Ct));
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
    }
}
