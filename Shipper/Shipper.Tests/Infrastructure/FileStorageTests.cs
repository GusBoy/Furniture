using System.Text.Json.Nodes;
using Shipper.Application.Install;
using Shipper.Application.Options;
using Shipper.Application.Shipments;
using Shipper.Infrastructure.Options;
using Shipper.Infrastructure.Storage;
using Shipper.Tests.Fakes;

namespace Shipper.Tests.Infrastructure;

/// <summary>The boats site's files keep the legacy names and JSON, so the old App_Data folder can be copied over as is.</summary>
public sealed class FileStorageTests : IDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly StoreHash Store = StoreHash.Parse("abc123");

    private readonly string root = Directory.CreateTempSubdirectory("shipper-files-").FullName;

    public void Dispose() => Directory.Delete(root, recursive: true);

    private Microsoft.Extensions.Options.IOptions<StorageOptions> Storage => Opt.Of(new StorageOptions { DataPath = root });

    [Fact]
    public async Task A_products_file_written_by_the_legacy_site_is_read()
    {
        await File.WriteAllTextAsync(Path.Combine(root, "Products-abc123.bin"), """
            [
              {
                "id": 11,
                "name": "Bay boat",
                "price": "1000.5",
                "images": [ { "url_standard": "x" } ],
                "weight": 500.25,
                "sku": "B1",
                "width": 96.0,
                "depth": 125.0,
                "height": 35.0,
                "cost_price": 800.0,
                "upc": "",
                "custom_url": { "url": "/bay-boat/", "is_customized": false }
              }
            ]
            """, Ct);

        var products = await new FileStoreProductCatalog(Storage).GetAsync(Store, Ct);

        Assert.Equal(
            [new StoredProduct(11, "B1", "Bay boat", "1000.5", 500.25, 96, 125, 35, 800f, "", new StoredProductUrl("/bay-boat/", false))],
            products);
    }

    [Fact]
    public async Task Products_are_written_in_the_legacy_shape_and_read_back()
    {
        var catalog = new FileStoreProductCatalog(Storage);
        StoredProduct[] products = [new(11, "B1", "Bay boat", "1000.5", 500.25, 96, 125, 35, null, null, null)];

        await catalog.SaveAsync(Store, products, Ct);

        var json = JsonNode.Parse(await File.ReadAllTextAsync(Path.Combine(root, "Products-abc123.bin"), Ct))!.AsArray();
        Assert.Equal(
            ["id", "name", "price", "weight", "sku", "width", "depth", "height"],
            json[0]!.AsObject().Select(p => p.Key));
        Assert.Equal(products, await new FileStoreProductCatalog(Storage).GetAsync(Store, Ct));
    }

    [Fact]
    public async Task A_store_without_a_products_file_has_no_products() =>
        Assert.Empty(await new FileStoreProductCatalog(Storage).GetAsync(Store, Ct));

    [Fact]
    public async Task The_install_file_keeps_the_legacy_shape()
    {
        var store = new FileInstallationStore(Storage, new ManualTimeProvider(DateTimeOffset.UnixEpoch));

        await store.SaveAsync(new Installation(Store, "42", "owner@example.com", "token-1"), Ct);

        var json = JsonNode.Parse(await File.ReadAllTextAsync(Path.Combine(root, "Settings-abc123.bin"), Ct))!.AsObject();
        Assert.Equal(["UserId", "StoreId", "UserEmail", "AccessToken"], json.Select(p => p.Key));
        Assert.Equal(42, (int)json["UserId"]!);
        Assert.Equal(new Installation(Store, "42", "owner@example.com", "token-1"), await store.FindAsync(Store, Ct));
    }

    [Fact]
    public async Task Uninstall_renames_the_install_file_with_a_timestamp_that_is_valid_on_windows()
    {
        var store = new FileInstallationStore(Storage, new ManualTimeProvider(new DateTimeOffset(2026, 12, 17, 18, 5, 9, TimeSpan.Zero)));
        await store.SaveAsync(new Installation(Store, "42", null, "token-1"), Ct);

        await store.RemoveAsync(Store, Ct);
        await store.RemoveAsync(Store, Ct);

        Assert.Null(await store.FindAsync(Store, Ct));
        Assert.Equal(["Settings-abc123_20261217T180509Z.bin"], Directory.GetFiles(root).Select(Path.GetFileName));
    }

    [Fact]
    public void The_zip_list_holds_one_zip_per_line()
    {
        var path = Path.Combine(root, "zips.txt");
        File.WriteAllLines(path, ["10001", " 10002 ", "", "10003"]);
        var options = Sites.Furniture();
        options.LocalDelivery.ZipListPath = path;

        var zips = new ZipListFile(Opt.Of<ShipperOptions>(options));

        Assert.True(zips.Contains("10002"));
        Assert.True(zips.Contains("10003"));
        Assert.False(zips.Contains("99999"));
        Assert.False(zips.Contains(""));
    }
}
