using System.Net;
using System.Text;
using FurnitureWorker.Application.Boxes;
using FurnitureWorker.Application.Work;
using FurnitureWorker.Tests.Fakes;
using FurnitureWorker.Tests.Infrastructure;

namespace FurnitureWorker.Tests.Web;

/// <summary>The legacy routes and answers over HTTP. Same collection as the log bridge tests: both set Program.Sink.</summary>
[Collection(nameof(LegacyLogGroup))]
public sealed class WorkEndpointsTests : IAsyncLifetime
{
    private readonly WorkerFactory factory = new();
    private HttpClient client = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        factory.Boxes.Rows.Add(new SkuBox("A1", "Beds", "[1]", 1));
        factory.Stores.Stores.Add(InMemoryFilterStores.Store("store1", WorkerFactory.Login));
        client = factory.CreateClient();
        await Wait.UntilAsync(() => factory.Boxes.Loads > 0);
    }

    public async ValueTask DisposeAsync()
    {
        client.Dispose();
        await factory.DisposeAsync();
    }

    private static HttpRequestMessage Request(HttpMethod method, string path, string? key = WorkerFactory.Key, string? body = null)
    {
        var request = new HttpRequestMessage(method, path);
        if (key is not null)
        {
            request.Headers.Add("Client_Id", key);
        }

        request.Headers.Add("login", WorkerFactory.Login);
        if (body is not null)
        {
            request.Content = new StringContent(body, Encoding.UTF8, "application/json");
        }

        return request;
    }

    private async Task<string> Send(HttpRequestMessage request)
    {
        using var response = await client.SendAsync(request, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        return await response.Content.ReadAsStringAsync(Ct);
    }

    [Fact]
    public async Task GetBoxes_answers_the_legacy_JSON() =>
        Assert.Equal(
            """[{"ComplexSku":"A1","Category":"Beds","Boxes":"[1]","IsAssembly":1}]""",
            await Send(Request(HttpMethod.Post, "/api/Work/GetBoxes", body: """["A1","Z9"]""")));

    [Fact]
    public async Task Routes_are_case_insensitive_like_Web_API() =>
        Assert.StartsWith("[", await Send(Request(HttpMethod.Post, "/api/work/getboxes", body: """["A1"]""")), StringComparison.Ordinal);

    [Fact]
    public async Task A_wrong_key_gets_the_legacy_text_as_a_JSON_string() =>
        Assert.Equal("\"Access denied for this domain\"", await Send(Request(HttpMethod.Post, "/api/Work/GetBoxes", key: "wrong", body: """["A1"]""")));

    [Fact]
    public async Task A_body_that_is_not_a_list_of_skus_finds_nothing() =>
        Assert.Equal("\"Can not find domain\"", await Send(Request(HttpMethod.Post, "/api/Work/GetBoxes", body: "{oops")));

    [Fact]
    public async Task RunFilter_starts_a_run_and_StatusFilter_shows_it()
    {
        Assert.Equal("\"Executed\"", await Send(Request(HttpMethod.Get, "/api/Work/RunFilter/store1")));
        Assert.StartsWith("\"Running since ", await Send(Request(HttpMethod.Get, "/api/Work/StatusFilter?id=store1")), StringComparison.Ordinal);

        factory.Feed.Finish("store1");
        await Wait.UntilAsync(() => factory.Feed.Started.Count == 1);
    }

    [Fact]
    public async Task StatusFilter_without_an_id_lists_the_stores() =>
        Assert.Equal(
            """[{"Name":"Store store1","Domain":"store1.example.com","StoreID":"store1","WebDavPath":"/dav/store1","DontLoadProductsFromSubCats":false,"DontAddCatsToFilter":false,"Status":"Not running","LastUpdated":"---"}]""",
            await Send(Request(HttpMethod.Get, "/api/Work/StatusFilter")));

    [Fact]
    public async Task GetFilterDomains_lists_the_stores_with_their_settings() =>
        Assert.Equal(
            """[{"Name":"Store store1","Domain":"store1.example.com","StoreID":"store1","WebDavPath":"/dav/store1","DontLoadProductsFromSubCats":false,"DontAddCatsToFilter":true,"Status":null,"LastUpdated":null}]""",
            await Send(Request(HttpMethod.Get, "/api/Work/GetFilterDomains")));

    [Fact]
    public async Task GetFilterDomains_needs_the_key() =>
        Assert.Equal("\"" + WorkMessages.AccessDenied + "\"", await Send(Request(HttpMethod.Get, "/api/Work/GetFilterDomains", key: null)));

    [Fact]
    public async Task Health_is_up_and_ready_once_the_boxes_are_loaded()
    {
        using var live = await client.GetAsync(new Uri("/health", UriKind.Relative), Ct);
        Assert.Equal(HttpStatusCode.OK, live.StatusCode);

        await Wait.UntilAsync(() => factory.Services.GetService(typeof(SkuBoxCache)) is SkuBoxCache { IsLoaded: true });
        using var ready = await client.GetAsync(new Uri("/health/ready", UriKind.Relative), Ct);
        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
    }

    [Fact]
    public async Task Other_routes_are_not_found()
    {
        using var response = await client.GetAsync(new Uri("/api/Work/Print", UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
