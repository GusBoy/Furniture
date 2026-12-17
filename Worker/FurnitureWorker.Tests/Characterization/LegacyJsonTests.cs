using FurnitureCommon;
using FurnitureDatabase.Model;
using FurnitureWorker.Application.Work;
using FurnitureWorker.Infrastructure.Legacy;
using Newtonsoft.Json;

namespace FurnitureWorker.Tests.Characterization;

/// <summary>
/// The Work API's JSON next to what the legacy Web API wrote for the legacy types (Newtonsoft, default settings): the
/// shipping-rate apps and the client admin deserialize it, so it must not change.
/// </summary>
public sealed class LegacyJsonTests
{
    [Fact]
    public void A_box_row_reads_the_same_as_the_legacy_SkuBoxesDTO()
    {
        var legacy = new SkuBoxesDTO { ComplexSku = "A1-B2", Category = "Beds", Boxes = "[{\"h\":10}]", IsAssembly = 1 };

        var mapped = LegacySkuBoxSource.ToSkuBox(legacy);

        Assert.Equal(JsonConvert.SerializeObject(new[] { legacy }), JsonConvert.SerializeObject(new[] { mapped }));
    }

    [Fact]
    public void A_store_reads_the_same_as_the_legacy_DomainsInfo()
    {
        var legacy = new DomainsInfo
        {
            Name = "Store", Domain = "shop.example.com", StoreID = "abc", WebDavPath = "/dav", DontLoadProductsFromSubCats = true,
            DontAddCatsToFilter = false, Status = "Not running", LastUpdated = "---",
        };
        var mapped = new DomainInfo("Store", "shop.example.com", "abc", "/dav", true, false, "Not running", "---");

        Assert.Equal(JsonConvert.SerializeObject(legacy), JsonConvert.SerializeObject(mapped));
    }

    [Fact]
    public void A_text_answer_is_a_JSON_string_as_the_legacy_formatter_wrote_it() =>
        Assert.Equal("\"Access denied for this domain\"", JsonConvert.SerializeObject(WorkReply.Text(WorkMessages.AccessDenied).Body));

    [Fact]
    public void A_filter_store_keeps_every_field_the_API_reads()
    {
        var row = new BigcommerceSetting
        {
            StoreId = "abc", Name = "Store", Domain = "shop.example.com", WebDavPath = "/dav", Logins = "owner@example.com",
            DontAddCatsToFilter = true, DontLoadProductsFromSubCats = true,
        };

        var store = LegacyFilterStores.ToFilterStore(row);

        Assert.Equal(new("abc", "Store", "shop.example.com", "/dav", "owner@example.com", true, true), store);
    }
}
