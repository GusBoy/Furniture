using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Shipper.Application.Freight;
using Shipper.Infrastructure.FreightClub;
using Shipper.Infrastructure.Options;
using Shipper.Tests.Fakes;

namespace Shipper.Tests.Infrastructure;

public sealed class FreightClubTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static readonly FreightRateRequest Request = new(
        "c77",
        new DateOnly(2026, 12, 20),
        new FreightLocation("1 Warehouse Way", null, "Origin City", "45001", "US", "Commercial"),
        new FreightLocation("2 Test Street", null, "Test City", "10001", "US", "Residential"),
        new FreightMoney("USD", 100),
        "Threshold");

    private const string Answer = """
        {"Quote":"Q-9","TotalNetCharge":{"Value":150.5,"Unit":"usd"},
         "CompositeRateQuote":[{"Quotes":[
           {"NetCharge":150.5,"ServiceLevel":"Threshold","ServiceLevelDescription":"Threshold delivery","CarrierName":"Alpha Inc.","CarrierScacCode":"AAAA","TransitDays":4.5,"CarrierId":12},
           {"NetCharge":null,"ServiceLevel":"Threshold","CarrierScacCode":"BBBB","TransitDays":3},
           {"NetCharge":90,"ServiceLevel":"WhiteGlove","CarrierScacCode":"CCCC","TransitDays":null}]}]}
        """;

    private static (FreightClubRateService Service, StubHandler Handler) Service(Func<HttpRequestMessage, string, HttpResponseMessage> respond, bool getRates = false)
    {
        var handler = new StubHandler(respond);
        var options = new FreightClubOptions { BaseUrl = "https://freight.example.test/api/", ApiKey = "test-key", MaxTimeSeconds = 25, UseGetRates = getRates };
        var service = new FreightClubRateService(new HttpClient(handler), Opt.Of(options), Opt.Of(Sites.Furniture()), NullLogger<FreightClubRateService>.Instance);
        return (service, handler);
    }

    [Fact]
    public async Task Posts_the_legacy_json_with_the_bearer_key_and_reads_the_quotes()
    {
        var (service, handler) = Service((_, _) => StubHandler.Json(Answer));

        var result = await service.GetRatesAsync(Request, Ct);

        var (sent, body) = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, sent.Method);
        Assert.Equal("https://freight.example.test/api/Rate/GetRate?maxTime=25", sent.RequestUri!.ToString());
        Assert.Equal("Bearer test-key", sent.Headers.Authorization!.ToString());
        Assert.Contains("en", sent.Headers.AcceptLanguage.Select(l => l.Value));
        Assert.Contains("application/json", sent.Headers.Accept.Select(a => a.MediaType));
        Assert.Equal("application/json", sent.Content!.Headers.ContentType!.MediaType);
        Assert.Equal(FreightClubWire.Serialize(FreightClubWire.ToWire(Request, "yyyy-MM-dd")), body);

        var quoted = Assert.IsType<FreightRateResult.Quoted>(result);
        Assert.Equal("Q-9", quoted.QuoteId);
        Assert.Equal("usd", quoted.ChargeUnit);

        // Quotes without a price or transit time are dropped (the legacy code failed the whole answer on them).
        var quote = Assert.Single(quoted.Quotes!);
        Assert.Equal(new FreightQuote("AAAA", 12, "Alpha Inc.", "Threshold", "Threshold delivery", 150.5f, 4.5f), quote);
    }

    [Fact]
    public async Task Get_rates_mode_uses_the_get_rates_endpoint()
    {
        var (service, handler) = Service((_, _) => StubHandler.Json(Answer), getRates: true);

        await service.GetRatesAsync(Request, Ct);

        Assert.Equal("https://freight.example.test/api/Rate/GetRates?maxTime=25", handler.Requests[0].Request.RequestUri!.ToString());
    }

    [Fact]
    public async Task An_error_code_answer_is_a_refusal()
    {
        var (service, _) = Service((_, _) => StubHandler.Json("\"Error Code 12: The zip is not valid\"", HttpStatusCode.BadRequest));

        var result = await service.GetRatesAsync(Request, Ct);

        Assert.Equal(new FreightRateResult.Refused("Error Code 12: The zip is not valid"), result);
    }

    [Theory]
    [InlineData("<html>oops</html>", HttpStatusCode.InternalServerError)]
    [InlineData("not json", HttpStatusCode.OK)]
    [InlineData("{\"Quote\":\"Q\"}", HttpStatusCode.OK)]
    public async Task Anything_else_is_unavailable(string body, HttpStatusCode status)
    {
        var (service, _) = Service((_, _) => StubHandler.Json(body, status));

        Assert.IsType<FreightRateResult.Unavailable>(await service.GetRatesAsync(Request, Ct));
    }

    [Fact]
    public async Task A_network_failure_is_unavailable()
    {
        var (service, _) = Service((_, _) => throw new HttpRequestException("down"));

        Assert.IsType<FreightRateResult.Unavailable>(await service.GetRatesAsync(Request, Ct));
    }

    [Fact]
    public void An_empty_quote_list_is_an_answer_without_quotes() =>
        Assert.Equal(new FreightRateResult.Quoted("Q", null, null), FreightClubWire.Read("{\"Quote\":\"Q\",\"CompositeRateQuote\":[]}"));
}
