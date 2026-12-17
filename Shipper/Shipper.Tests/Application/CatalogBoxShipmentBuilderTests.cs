using Shipper.Application.Contracts;
using Shipper.Application.Freight;
using Shipper.Application.Options;
using Shipper.Application.Shipments;
using Shipper.Tests.Fakes;

namespace Shipper.Tests.Application;

/// <summary>Furniture: each cart line becomes its catalog boxes (legacy ShipperProvider rate, box loop).</summary>
public sealed class CatalogBoxShipmentBuilderTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly InMemoryBoxCatalog catalog = new();
    private readonly ShipperOptions options = Sites.Furniture();

    private Task<ShipmentDraft?> BuildAsync(params CartItem[] items) =>
        new CatalogBoxShipmentBuilder(catalog, Opt.Of(options)).BuildAsync(Carts.Request(items), null, Ct);

    [Fact]
    public async Task Each_catalog_box_is_a_freight_box_priced_from_the_catalog()
    {
        catalog.Add("A100", "Bedroom", needsAssembly: false, new CatalogBox(10, 20, 30, 40, 100), new CatalogBox(5, 6, 7, 8, 50));

        var draft = await BuildAsync(Carts.Item("A100[139463", quantity: 2, name: "Bed"));

        Assert.NotNull(draft);
        Assert.Equal("c77", draft.OrderReference);
        Assert.Null(draft.Pallets);
        Assert.False(draft.NeedsAssembly);
        Assert.Empty(draft.Problems);
        Assert.Collection(
            draft.Boxes!,
            first =>
            {
                Assert.Equal("Bed", first.Description);
                Assert.Equal("A100[1]", first.Sku);
                Assert.Equal(2, first.Quantity);
                Assert.Equal(FreightCategories.CasedGoodsFurniture, first.CategoryId);
                Assert.Equal(new FreightMoney("USD", (float)119.99), first.DeclaredValue);
                Assert.Equal(new FreightDimension("Inch", 30, 20, 10), first.Dimension);
                Assert.Equal(new FreightWeight("LB", 40), first.Weight);
            },
            second =>
            {
                Assert.Equal("A100[2]", second.Sku);
                Assert.Equal(new FreightMoney("USD", (float)59.99), second.DeclaredValue);
                Assert.Equal(new FreightDimension("Inch", 7, 6, 5), second.Dimension);
            });

        // Legacy: the total adds each box once, whatever the quantity.
        Assert.Equal(new FreightMoney("USD", (float)119.99 + (float)59.99), draft.TotalDeclaredValue);
    }

    [Fact]
    public async Task The_catalog_is_asked_for_the_skus_without_the_variant_suffix()
    {
        await BuildAsync(Carts.Item("A100[139463"), Carts.Item("B200"));

        Assert.Equal(["A100", "B200"], catalog.Asked.Single());
    }

    [Fact]
    public async Task Coaster_boxes_use_the_coaster_multiplier()
    {
        catalog.Add("CST-9", "Living", needsAssembly: false, new CatalogBox(10, 10, 10, 10, 100));

        var draft = await BuildAsync(Carts.Item("CST-9"));

        Assert.Equal((float)149.99, draft!.Boxes![0].DeclaredValue.Value);
    }

    [Fact]
    public async Task An_unknown_sku_ships_as_one_box_with_the_cart_sizes()
    {
        var draft = await BuildAsync(Carts.Item("ZZ", length: 20, width: 30, height: 40, weight: 50, amount: 100, dimensionUnits: "cm", weightUnits: "kg"));

        var box = Assert.Single(draft!.Boxes!);
        Assert.Equal("ZZ[1]", box.Sku);
        Assert.Equal(FreightCategories.CasedGoodsFurniture, box.CategoryId);
        Assert.Equal(new FreightDimension("cm", 20, 30, 40), box.Dimension);
        Assert.Equal(new FreightWeight("KG", 50), box.Weight);
        Assert.Equal((float)119.99, box.DeclaredValue.Value);
        Assert.False(draft.NeedsAssembly);
    }

    [Fact]
    public async Task A_box_without_size_is_reported_and_left_out_but_still_counted_in_the_total()
    {
        catalog.Add("FLAT", "Bedroom", needsAssembly: false, new CatalogBox(0, 20, 30, 40, 100));

        var draft = await BuildAsync(Carts.Item("FLAT"));

        Assert.Empty(draft!.Boxes!);
        Assert.Equal(RateMessage.Error("There isn't dimensions of the product FLAT. Can't calculate delivery"), Assert.Single(draft.Problems));
        Assert.Equal((float)119.99, draft.TotalDeclaredValue.Value);
    }

    [Fact]
    public async Task Assembly_is_needed_when_any_catalog_product_needs_it()
    {
        catalog.Add("A", "Bedroom", needsAssembly: false, new CatalogBox(1, 1, 1, 1, 10));
        catalog.Add("B", "Bedroom", needsAssembly: true, new CatalogBox(1, 1, 1, 1, 10));

        var draft = await BuildAsync(Carts.Item("A"), Carts.Item("B"));

        Assert.True(draft!.NeedsAssembly);
    }

    [Theory]
    [InlineData("A1", "Mattresses / Queen", "1169")]
    [InlineData("CST-1", "mattresses", "344")]
    [InlineData("CST-1", "Bedroom", "610")]
    [InlineData("A1", "", "610")]
    [InlineData("A1", null, "610")]
    public void The_freight_category_follows_the_catalog_category(string sku, string? category, string expected) =>
        Assert.Equal(expected, CatalogBoxShipmentBuilder.CategoryOf(sku, category, "CST-"));
}
