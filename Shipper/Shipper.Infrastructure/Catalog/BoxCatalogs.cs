using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Shipper.Application.Shipments;
using Shipper.Infrastructure.Options;
using Shipper.Infrastructure.Storage;

namespace Shipper.Infrastructure.Catalog;

/// <summary>The furniture service's cached boxes (POST {BaseUrl}/api/Work/GetBoxes), as the legacy GetCachedAllDTO.</summary>
public sealed partial class FurnitureServiceBoxCatalog(
    HttpClient http,
    IOptions<CatalogServiceOptions> options,
    ILogger<FurnitureServiceBoxCatalog> logger) : IBoxCatalog
{
    private const string UnknownDomain = "Can not find domain";

    public async Task<IReadOnlyList<CatalogProduct>> FindAsync(IReadOnlyCollection<string> skus, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(skus);
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.BaseUrl) || skus.Count == 0)
        {
            return [];
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(settings.BaseUrl.TrimEnd('/') + "/api/Work/GetBoxes", UriKind.Absolute))
        {
            Content = new StringContent(JsonConvert.SerializeObject(skus), Encoding.UTF8, "application/json"),
        };
        request.Headers.TryAddWithoutValidation("Client_Id", settings.ClientId);
        request.Headers.TryAddWithoutValidation("Login", settings.Login);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var response = await http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var content = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (content == UnknownDomain)
        {
            LogUnknownDomain(logger);
            return [];
        }

        response.EnsureSuccessStatusCode();
        var rows = JsonConvert.DeserializeObject<List<CatalogRow>>(content) ?? [];
        return CatalogRow.ToProducts(rows, logger);
    }

    [LoggerMessage(EventId = 4201, Level = LogLevel.Warning, Message = "The catalog service does not know this client")]
    private static partial void LogUnknownDomain(ILogger logger);
}

/// <summary>The ProductImported table, as the legacy GetSkuBoxesDTO (same columns and JSON test).</summary>
public sealed class SqlBoxCatalog(SqlConnectionFactory connections) : IBoxCatalog
{
    private const string Select =
        "SELECT [ComplexSku], Boxes, [CategoryWondersign] AS Category, " +
        "CASE WHEN (JSON_VALUE(CAST(FullData AS NVARCHAR(MAX)),'$.itemConsumerAssembly')='Assembly Required') THEN 1 ELSE 0 END AS [IsAssembly] " +
        "FROM ProductImported WHERE [ComplexSku] IN (";

    public async Task<IReadOnlyList<CatalogProduct>> FindAsync(IReadOnlyCollection<string> skus, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(skus);
        if (skus.Count == 0)
        {
            return [];
        }

        var connection = await connections.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using (connection.ConfigureAwait(false))
        {
            var names = skus.Select((_, i) => "@s" + i.ToString(CultureInfo.InvariantCulture)).ToList();
            using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Only parameter names are added; the SKUs themselves are parameters.
            command.CommandText = Select + string.Join(", ", names) + ")";
#pragma warning restore CA2100
            var index = 0;
            foreach (var sku in skus)
            {
                command.Parameters.Add(new SqlParameter(names[index++], System.Data.SqlDbType.NVarChar, 255) { Value = sku });
            }

            var rows = new List<CatalogRow>();
            var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            await using (reader.ConfigureAwait(false))
            {
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    rows.Add(new CatalogRow(
                        reader.IsDBNull(0) ? null : reader.GetString(0),
                        reader.IsDBNull(1) ? null : reader.GetString(1),
                        reader.IsDBNull(2) ? null : reader.GetString(2),
                        reader.GetInt32(3)));
                }
            }

            return CatalogRow.ToProducts(rows, logger: null);
        }
    }
}

/// <summary>The service first; the database when it finds nothing or fails.</summary>
public sealed partial class FallbackBoxCatalog(IBoxCatalog primary, IBoxCatalog fallback, ILogger<FallbackBoxCatalog> logger) : IBoxCatalog
{
    public async Task<IReadOnlyList<CatalogProduct>> FindAsync(IReadOnlyCollection<string> skus, CancellationToken cancellationToken)
    {
        try
        {
            var found = await primary.FindAsync(skus, cancellationToken).ConfigureAwait(false);
            if (found.Count > 0)
            {
                return found;
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            LogPrimaryFailed(logger, ex);
        }

        return await fallback.FindAsync(skus, cancellationToken).ConfigureAwait(false);
    }

    [LoggerMessage(EventId = 4202, Level = LogLevel.Warning, Message = "The catalog service failed; reading the boxes from the database")]
    private static partial void LogPrimaryFailed(ILogger logger, Exception exception);
}

/// <summary>One row of the box catalog in the legacy SkuBoxesDTO shape; Boxes is the Algo.Box[] JSON.</summary>
public sealed record CatalogRow(string? ComplexSku, string? Boxes, string? Category, int IsAssembly)
{
    public CatalogProduct? ToProduct()
    {
        if (string.IsNullOrEmpty(ComplexSku) || string.IsNullOrWhiteSpace(Boxes))
        {
            return null;
        }

        List<WireBox>? boxes;
        try
        {
            boxes = JsonConvert.DeserializeObject<List<WireBox>>(Boxes);
        }
        catch (JsonException)
        {
            return null;
        }

        if (boxes is null)
        {
            return null;
        }

        return new CatalogProduct(
            ComplexSku,
            Category,
            boxes.Select(b => new CatalogBox(b.Height, b.Width, b.Depth, b.Weight, b.BasePrice)).ToList(),
            IsAssembly == 1);
    }

    internal static IReadOnlyList<CatalogProduct> ToProducts(IEnumerable<CatalogRow> rows, ILogger? logger)
    {
        var products = new List<CatalogProduct>();
        foreach (var row in rows)
        {
            var product = row.ToProduct();
            if (product is null)
            {
                if (logger is not null)
                {
                    CatalogLog.UnreadableRow(logger, row.ComplexSku);
                }

                continue;
            }

            products.Add(product);
        }

        return products;
    }

    private sealed record WireBox(float Height, float Width, float Depth, float Weight, float BasePrice);
}

internal static partial class CatalogLog
{
    [LoggerMessage(EventId = 4203, Level = LogLevel.Warning, Message = "Catalog row {Sku} has unreadable boxes and is skipped")]
    public static partial void UnreadableRow(ILogger logger, string? sku);
}
