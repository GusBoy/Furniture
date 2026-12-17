using FurnitureWorker.Application.Work;
using Newtonsoft.Json;

namespace FurnitureWorker.Hosting;

/// <summary>
/// The legacy Web API routes (api/{controller}/{action}/{id}) of WorkController, answered like the Web API JSON formatter
/// did: HTTP 200, Newtonsoft JSON, a text as a JSON string. Headers: Client_Id (the key) and login (the store login).
/// Routes are case-insensitive, as before; the id may also come as ?id=.
/// </summary>
public static class WorkEndpoints
{
    public const string ClientIdHeader = "Client_Id";
    public const string LoginHeader = "login";

    /// <param name="boxes">Map GetBoxes (the furniture route); the filter-only service leaves it out.</param>
    public static IEndpointRouteBuilder MapWorkApi(this IEndpointRouteBuilder endpoints, bool boxes = true)
    {
        var work = endpoints.MapGroup("/api/Work");

        if (boxes)
        {
            work.MapPost("/GetBoxes", async (HttpRequest request, WorkApi api) =>
            {
                var skus = await ReadSkusAsync(request).ConfigureAwait(false);
                return Json(api.GetBoxes(Header(request, ClientIdHeader), skus));
            });
        }

        work.MapGet("/RunFilter/{id?}", async (HttpRequest request, string? id, WorkApi api, IHostApplicationLifetime lifetime) =>
            Json(await api.RunFilterAsync(
                Header(request, ClientIdHeader), Header(request, LoginHeader), id ?? request.Query["id"], lifetime.ApplicationStopping,
                request.HttpContext.RequestAborted).ConfigureAwait(false)));

        work.MapGet("/StatusFilter/{id?}", async (HttpRequest request, string? id, WorkApi api) =>
        {
            var clientId = Header(request, ClientIdHeader);
            var login = Header(request, LoginHeader);
            id ??= request.Query["id"];
            return Json(string.IsNullOrEmpty(id)
                ? await api.StatusAllAsync(clientId, login, request.HttpContext.RequestAborted).ConfigureAwait(false)
                : await api.StatusFilterAsync(clientId, login, id, request.HttpContext.RequestAborted).ConfigureAwait(false));
        });

        work.MapGet("/GetFilterDomains/{id?}", async (HttpRequest request, WorkApi api) =>
            Json(await api.GetFilterDomainsAsync(
                Header(request, ClientIdHeader), Header(request, LoginHeader), request.HttpContext.RequestAborted).ConfigureAwait(false)));

        return endpoints;
    }

    /// <summary>The legacy GetBoxes took [FromBody] string[] (JSON array). Anything else reads as no SKUs.</summary>
    internal static async Task<IReadOnlyCollection<string>?> ReadSkusAsync(HttpRequest request)
    {
        using var reader = new StreamReader(request.Body);
        var body = await reader.ReadToEndAsync(request.HttpContext.RequestAborted).ConfigureAwait(false);
        try
        {
            return JsonConvert.DeserializeObject<string[]>(body);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? Header(HttpRequest request, string name) =>
        request.Headers.TryGetValue(name, out var values) ? values.FirstOrDefault() : null;

    private static IResult Json(WorkReply reply) =>
        Results.Text(JsonConvert.SerializeObject(reply.Body), "application/json; charset=utf-8");
}
