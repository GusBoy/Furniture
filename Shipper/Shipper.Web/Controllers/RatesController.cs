using System.Reflection;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Shipper.Application.Contracts;
using Shipper.Application.Rates;

namespace Shipper.Web.Controllers;

/// <summary>
/// The Shipping Provider API that BigCommerce calls at checkout. No user session: BigCommerce calls these server to
/// server (as the legacy sites did; the rate call carries no signature to check). Routes are unchanged.
/// </summary>
[ApiController]
[Route("provider")]
[IgnoreAntiforgeryToken]
public sealed partial class RatesController(QuoteRates quoteRates, ILogger<RatesController> logger) : ControllerBase
{
    private const string Json = "application/json";

    private static readonly JsonSerializerOptions Read = new(JsonSerializerDefaults.Web);
    private static readonly Lazy<string> CheckConnectionOptions = new(() => Embedded("check_connection_options.json"));
    private static readonly Lazy<string> Connection = new(() => Embedded("connection.json"));

    /// <summary>
    /// The rate quote. Anything we cannot quote (a body that is not a rate request, a cart we do not ship, FreightClub
    /// down) is an empty 200, which BigCommerce reads as "no rates from this carrier", as before.
    /// </summary>
    [HttpPost("rate")]
    public async Task<ContentResult> Rate(CancellationToken cancellationToken)
    {
        RateRequest? request;
        try
        {
            request = await JsonSerializer.DeserializeAsync<RateRequest>(Request.Body, Read, cancellationToken).ConfigureAwait(false);
        }
        catch (JsonException)
        {
            LogUnreadableRequest(logger);
            return NoQuote();
        }

        if (request is null)
        {
            return NoQuote();
        }

        var storeId = Request.Headers["X-Store-Id"].FirstOrDefault();
        RateResponse? response;
        try
        {
            response = await quoteRates.HandleAsync(request, storeId, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            // Checkout must not see a 500 from us; BigCommerce then shows its other carriers.
            LogQuoteFailed(logger, e);
            return NoQuote();
        }

        return response is null ? NoQuote() : Content(JsonSerializer.Serialize(response), Json, Encoding.UTF8);
    }

    /// <summary>The fixed answer of the legacy App_Data/check_connection_options.json.</summary>
    [AcceptVerbs("GET", "POST", Route = "check_connection_options")]
    public ContentResult CheckConnection() => Content(CheckConnectionOptions.Value, Json, Encoding.UTF8);

    /// <summary>The fixed answer of the legacy App_Data/connection.json.</summary>
    [AcceptVerbs("GET", "POST", Route = "connection")]
    public ContentResult ConnectionDetails() => Content(Connection.Value, Json, Encoding.UTF8);

    /// <summary>The legacy uptime probe (a CSS comment).</summary>
    [HttpGet("alive")]
    public ContentResult Alive() => Content("/*!\r\n * alive\r\n */", "text/css", Encoding.UTF8);

    private ContentResult NoQuote() => Content(string.Empty, Json, Encoding.UTF8);

    private static string Embedded(string name)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Shipper.Web.Responses." + name)
            ?? throw new InvalidOperationException($"The response {name} is not embedded.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    [LoggerMessage(EventId = 4401, Level = LogLevel.Information, Message = "A rate call with a body that is not a rate request")]
    private static partial void LogUnreadableRequest(ILogger logger);

    [LoggerMessage(EventId = 4402, Level = LogLevel.Error, Message = "The rate quote failed")]
    private static partial void LogQuoteFailed(ILogger logger, Exception exception);
}
