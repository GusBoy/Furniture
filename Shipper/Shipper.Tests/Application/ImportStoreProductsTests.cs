using Microsoft.Extensions.Logging.Abstractions;
using Shipper.Application.Install;
using Shipper.Application.Products;
using Shipper.Tests.Fakes;

namespace Shipper.Tests.Application;

/// <summary>Boats: the merchant's list of SKUs that ship on pallets (legacy Load POST).</summary>
public sealed class ImportStoreProductsTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly StoreHash Store = StoreHash.Parse("abc123");

    private readonly InMemoryInstallations installations = new();
    private readonly FakeStoreCatalog catalog = new();
    private readonly InMemoryStoreProducts products = new();

    private ImportStoreProducts Import() => new(installations, catalog, products, NullLogger<ImportStoreProducts>.Instance);

    [Fact]
    public void Skus_are_split_on_commas_and_new_lines_and_trimmed() =>
        Assert.Equal(["A", "B", "C", "D"], ImportStoreProducts.ParseSkus("A, B\r\nC,,\n D "));

    [Fact]
    public async Task Found_products_replace_the_list_and_the_missing_ones_are_named()
    {
        installations.Saved["abc123"] = new Installation(Store, "42", "owner@example.com", "token-9");
        products.Add("abc123", InMemoryStoreProducts.Product("OLD"));
        catalog.Products["B1"] = InMemoryStoreProducts.Product("B1", 11);
        catalog.Products["B2"] = InMemoryStoreProducts.Product("B2", 12);

        var result = await Import().HandleAsync(Store, "B1, NOPE\nB2", Ct);

        var imported = Assert.IsType<ImportResult.Imported>(result);
        Assert.Equal(["B1", "B2"], imported.Products.Select(p => p.Sku));
        Assert.Equal(["NOPE"], imported.NotFound);
        Assert.Equal(["B1", "B2"], products.Files["abc123"].Select(p => p.Sku));
        Assert.All(catalog.Tokens, t => Assert.Equal("token-9", t));
    }

    [Fact]
    public async Task An_empty_list_changes_nothing()
    {
        installations.Saved["abc123"] = new Installation(Store, "42", null, "token-9");
        products.Add("abc123", InMemoryStoreProducts.Product("OLD"));

        var result = await Import().HandleAsync(Store, " , \n", Ct);

        Assert.Equal(["OLD"], Assert.IsType<ImportResult.NoSkus>(result).Products.Select(p => p.Sku));
        Assert.Equal(["OLD"], products.Files["abc123"].Select(p => p.Sku));
    }

    [Fact]
    public async Task A_store_that_is_not_installed_cannot_import() =>
        Assert.IsType<ImportResult.NotInstalled>(await Import().HandleAsync(Store, "B1", Ct));
}
