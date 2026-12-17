using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Shipper.Application.Install;
using Shipper.Application.Products;
using Shipper.Application.Shipments;

namespace Shipper.Infrastructure.BigCommerce;

/// <summary>The two store API calls the app makes, with the store's token in X-Auth-Token.</summary>
public sealed partial class BigCommerceStoreApi(HttpClient http, ILogger<BigCommerceStoreApi> logger) : ICarrierConnector, IBigCommerceCatalog
{
    public async Task<bool> ConnectAsync(StoreHash store, string accessToken, string carrierCode, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(store);
        var body = JsonSerializer.Serialize(new { carrier_id = "carrier_" + carrierCode, connection = new { } });
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(store.Value + "/v2/shipping/carrier/connection", UriKind.Relative))
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        request.Headers.TryAddWithoutValidation("X-Auth-Token", accessToken);
        request.Headers.Accept.ParseAdd("application/json");

        using var response = await http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (response.IsSuccessStatusCode)
        {
            return true;
        }

        LogCarrierRefused(logger, store.Value, (int)response.StatusCode);
        return false;
    }

    public async Task<StoredProduct?> FindBySkuAsync(StoreHash store, string accessToken, string sku, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(sku);
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            new Uri(store.Value + "/v3/catalog/products?sku=" + WebUtility.UrlEncode(sku), UriKind.Relative));
        request.Headers.TryAddWithoutValidation("X-Auth-Token", accessToken);
        request.Headers.Accept.ParseAdd("application/json");

        using var response = await http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        await using (stream.ConfigureAwait(false))
        {
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
            if (!document.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            foreach (var item in data.EnumerateArray())
            {
                var itemSku = Text(item, "sku");
                if (string.Equals(itemSku, sku, StringComparison.OrdinalIgnoreCase))
                {
                    return ToProduct(item, itemSku!);
                }
            }

            return null;
        }
    }

    private static StoredProduct ToProduct(JsonElement item, string sku)
    {
        StoredProductUrl? url = null;
        if (item.TryGetProperty("custom_url", out var custom) && custom.ValueKind == JsonValueKind.Object)
        {
            url = new StoredProductUrl(
                Text(custom, "url"),
                custom.TryGetProperty("is_customized", out var customized) && customized.ValueKind == JsonValueKind.True);
        }

        return new StoredProduct(
            item.TryGetProperty("id", out var id) && id.TryGetInt32(out var number) ? number : 0,
            sku,
            Text(item, "name"),
            Text(item, "price"),
            Size(item, "weight"),
            Size(item, "width"),
            Size(item, "depth"),
            Size(item, "height"),
            item.TryGetProperty("cost_price", out var cost) && cost.ValueKind == JsonValueKind.Number ? cost.GetSingle() : null,
            Text(item, "upc"),
            url);
    }

    /// <summary>A string, or a number as invariant text (the legacy model kept price as a string).</summary>
    private static string? Text(JsonElement item, string name) =>
        !item.TryGetProperty(name, out var value) ? null : value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.GetDecimal().ToString(CultureInfo.InvariantCulture),
            _ => null,
        };

    private static double Size(JsonElement item, string name) =>
        item.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? Math.Round(value.GetDouble(), 2) : 0;

    [LoggerMessage(EventId = 4301, Level = LogLevel.Warning, Message = "BigCommerce refused the carrier connection for store {Store} (HTTP {Status})")]
    private static partial void LogCarrierRefused(ILogger logger, string store, int status);
}
