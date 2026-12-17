using Microsoft.Extensions.Logging.Abstractions;
using Shipper.Application.Contracts;
using Shipper.Application.Install;
using Shipper.Application.Options;
using Shipper.Application.Products;
using Shipper.Application.Rates;
using Shipper.Application.Shipments;
using Shipper.Tests.Fakes;
using FilterApp.Tests.Fakes;

namespace Shipper.Specs.Steps;

/// <summary>One scenario's world: the use cases of one site over in-memory doubles. Reqnroll creates one per scenario.</summary>
public sealed class ShipperWorld
{
    public const string Store = "abc123";

    public static readonly DateTimeOffset Now = new(2026, 12, 17, 15, 0, 0, TimeSpan.Zero);

    public ShipperOptions Options { get; set; } = Sites.Furniture();

    public FakeFreight Freight { get; } = new();

    public InMemoryBoxCatalog Boxes { get; } = new();

    public InMemoryStoreProducts Products { get; } = new();

    public InMemoryInstallations Installations { get; } = new();

    public FakeStoreCatalog StoreCatalog { get; } = new();

    public HashSet<string> LocalZips { get; } = [];

    public RateResponse? Response { get; set; }

    public ImportResult? Import { get; set; }

    public QuoteRates Rates()
    {
        var options = Opt.Of(Options);
        IShipmentBuilder builder = Options.Shipment == ShipmentSource.CatalogBoxes
            ? new CatalogBoxShipmentBuilder(Boxes, options)
            : new StoreProductShipmentBuilder(Products, options);
        return new QuoteRates(
            builder,
            Freight,
            new LocalDeliveryRule(new Zones([.. LocalZips]), options),
            new DispatchClock(new ManualTimeProvider(Now), options),
            options,
            NullLogger<QuoteRates>.Instance);
    }

    public ImportStoreProducts Importer() =>
        new(Installations, StoreCatalog, Products, NullLogger<ImportStoreProducts>.Instance);
}
