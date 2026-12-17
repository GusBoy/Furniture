using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Shipper.Application.Shipments;
using Shipper.Infrastructure.Catalog;
using Shipper.Infrastructure.Options;
using Shipper.Tests.Fakes;

namespace Shipper.Tests.Infrastructure;

public sealed class BoxCatalogTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private const string Rows = """
        [{"ComplexSku":"A1","Category":"Bedroom","Boxes":"[{\"Height\":10,\"Width\":20,\"Depth\":30,\"Weight\":40,\"BasePrice\":100.5}]","IsAssembly":1},
         {"ComplexSku":"B2","Category":null,"Boxes":"not json","IsAssembly":0}]
        """;

    private static (FurnitureServiceBoxCatalog Catalog, StubHandler Handler) Service(Func<HttpRequestMessage, string, HttpResponseMessage> respond, string baseUrl = "https://catalog.example.test")
    {
        var handler = new StubHandler(respond);
        var options = new CatalogServiceOptions { BaseUrl = baseUrl, ClientId = "test-client-id" };
        return (new FurnitureServiceBoxCatalog(new HttpClient(handler), Opt.Of(options), NullLogger<FurnitureServiceBoxCatalog>.Instance), handler);
    }

    [Fact]
    public async Task The_service_is_asked_with_the_legacy_headers_and_its_rows_become_products()
    {
        var (catalog, handler) = Service((_, _) => StubHandler.Json(Rows));

        var found = await catalog.FindAsync(["A1", "B2"], Ct);

        var (sent, body) = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, sent.Method);
        Assert.Equal("https://catalog.example.test/api/Work/GetBoxes", sent.RequestUri!.ToString());
        Assert.Equal("test-client-id", sent.Headers.GetValues("Client_Id").Single());
        Assert.Equal("orange5", sent.Headers.GetValues("Login").Single());
        Assert.Equal("[\"A1\",\"B2\"]", body);

        // A row whose boxes are not readable is left out; the cart sizes are used for it instead.
        var product = Assert.Single(found);
        Assert.Equal(new CatalogProduct("A1", "Bedroom", product.Boxes, NeedsAssembly: true), product);
        Assert.Equal([new CatalogBox(10, 20, 30, 40, 100.5f)], product.Boxes);
    }

    [Fact]
    public async Task An_unknown_domain_answer_is_an_empty_list()
    {
        var (catalog, _) = Service((_, _) => StubHandler.Json("Can not find domain"));

        Assert.Empty(await catalog.FindAsync(["A1"], Ct));
    }

    [Fact]
    public async Task Without_a_service_url_nothing_is_asked()
    {
        var (catalog, handler) = Service((_, _) => StubHandler.Json(Rows), baseUrl: "");

        Assert.Empty(await catalog.FindAsync(["A1"], Ct));
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task A_failing_service_throws()
    {
        var (catalog, _) = Service((_, _) => StubHandler.Json("boom", HttpStatusCode.InternalServerError));

        await Assert.ThrowsAnyAsync<HttpRequestException>(() => catalog.FindAsync(["A1"], Ct));
    }

    [Fact]
    public async Task The_database_is_used_when_the_service_finds_nothing_or_fails()
    {
        var primary = new InMemoryBoxCatalog();
        var fallback = new InMemoryBoxCatalog();
        fallback.Add("A1", "Bedroom", needsAssembly: false, new CatalogBox(1, 1, 1, 1, 1));
        var catalog = new FallbackBoxCatalog(primary, fallback, NullLogger<FallbackBoxCatalog>.Instance);

        Assert.Equal(["A1"], (await catalog.FindAsync(["A1"], Ct)).Select(p => p.Sku));

        primary.Add("A1", "Living", needsAssembly: false, new CatalogBox(2, 2, 2, 2, 2));
        Assert.Equal("Living", (await catalog.FindAsync(["A1"], Ct))[0].Category);
        Assert.Single(fallback.Asked);

        var failing = new FallbackBoxCatalog(new ThrowingCatalog(), fallback, NullLogger<FallbackBoxCatalog>.Instance);
        Assert.Equal("Bedroom", (await failing.FindAsync(["A1"], Ct))[0].Category);
    }

    private sealed class ThrowingCatalog : IBoxCatalog
    {
        public Task<IReadOnlyList<CatalogProduct>> FindAsync(IReadOnlyCollection<string> skus, CancellationToken cancellationToken) =>
            throw new HttpRequestException("down");
    }
}
