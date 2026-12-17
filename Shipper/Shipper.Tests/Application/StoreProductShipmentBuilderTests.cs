using Shipper.Application.Contracts;
using Shipper.Application.Freight;
using Shipper.Application.Options;
using Shipper.Application.Shipments;
using Shipper.Tests.Fakes;

namespace Shipper.Tests.Application;

/// <summary>Boats: the store's listed products ship on pallets, the rest of the cart as boxes (legacy ShipperProviderIndependence rate).</summary>
public sealed class StoreProductShipmentBuilderTests
{
    private const string Store = "store1";
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly InMemoryStoreProducts products = new();
    private readonly ShipperOptions options = Sites.Boats();

    private Task<ShipmentDraft?> BuildAsync(string? store, params CartItem[] items) =>
        new StoreProductShipmentBuilder(products, Opt.Of(options)).BuildAsync(Carts.Request(items), store, Ct);

    [Fact]
    public async Task Listed_products_go_on_pallets_and_the_rest_in_boxes()
    {
        products.Add(Store, InMemoryStoreProducts.Product("B1", name: "Bay boat"));

        var draft = await BuildAsync(
            Store,
            Carts.Item("B1", quantity: 2, length: 125, width: 96, height: 35, weight: 500, amount: 1000),
            Carts.Item("X9", quantity: 3, amount: 20, name: "Cover"));

        Assert.NotNull(draft);
        Assert.Equal("10001  2 Test Street ", draft.OrderReference);
        Assert.Null(draft.NeedsAssembly);
        var pallet = Assert.Single(draft.Pallets!);
        Assert.Equal("Bay boat", pallet.Description);
        Assert.Equal("B1", pallet.Sku);
        Assert.Equal(2, pallet.Quantity);
        Assert.Equal(new FreightMoney("usd", 1000), pallet.DeclaredValue);
        Assert.Equal(new FreightDimension("Inch", 125, 96, 35), pallet.Dimension);
        Assert.Equal(new FreightWeight("LB", 500), pallet.Weight);
        Assert.Equal(["347"], pallet.Categories);
        Assert.Equal("85", pallet.FreightClass);
        Assert.Equal("New", pallet.Condition);
        Assert.Equal(1, pallet.CartonCount);
        Assert.True(pallet.DoNotStack);
        Assert.Equal(string.Empty, pallet.UpcCode);

        var box = Assert.Single(draft.Boxes!);
        Assert.Equal("Cover", box.Description);
        Assert.Equal("X9", box.Sku);
        Assert.Equal(3, box.Quantity);
        Assert.Equal("347", box.CategoryId);
        Assert.Equal(new FreightMoney("USD", 20), box.DeclaredValue);
        Assert.Equal(string.Empty, box.UpcCode);

        Assert.Equal(new FreightMoney("USD", 2060), draft.TotalDeclaredValue);
    }

    [Fact]
    public async Task Other_items_are_left_out_when_the_site_ships_listed_products_only()
    {
        options.StoreProducts.IncludeOtherCartItems = false;
        products.Add(Store, InMemoryStoreProducts.Product("B1"));

        var draft = await BuildAsync(Store, Carts.Item("B1"), Carts.Item("X9"));

        Assert.Null(draft!.Boxes);
        Assert.Equal(100, draft.TotalDeclaredValue.Value);
    }

    [Fact]
    public async Task An_other_item_without_size_is_reported_and_left_out_but_still_counted()
    {
        products.Add(Store, InMemoryStoreProducts.Product("B1"));

        var draft = await BuildAsync(Store, Carts.Item("B1", amount: 1000), Carts.Item("X9", height: 0, amount: 20));

        Assert.Empty(draft!.Boxes!);
        Assert.Equal(RateMessage.Error("There isn't dimensions of the product X9. Can't calculate delivery"), Assert.Single(draft.Problems));
        Assert.Equal(1020, draft.TotalDeclaredValue.Value);
    }

    [Fact]
    public async Task No_store_or_no_listed_product_means_no_quote()
    {
        products.Add(Store, InMemoryStoreProducts.Product("B1"));

        Assert.Null(await BuildAsync(null, Carts.Item("B1")));
        Assert.Null(await BuildAsync("not a store!", Carts.Item("B1")));
        Assert.Null(await BuildAsync(Store, Carts.Item("X9")));
    }
}
