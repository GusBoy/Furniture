using System.Text;
using System.Text.Json.Nodes;
using OrangeFilters.Analytics.Admin;
using Xunit;

namespace OrangeFilters.Analytics.Tests;

/// <summary>POST /a (design, decisions 8 and 23): what the admin sends, how settings snapshots are cleaned and compared.</summary>
public sealed class AdminParseTests
{
    private static AdminParseResult Parse(string json) => AdminParse.Parse(Encoding.UTF8.GetBytes(json));

    [Fact]
    public void A_plain_event_is_read()
    {
        var r = Parse("""{"name":"app_opened","store":"abc123","user":"42"}""");
        Assert.Null(r.Error);
        Assert.Equal(("app_opened", "abc123", "42"), (r.Request!.Name, r.Request.StoreHash, r.Request.User));
        Assert.Empty(r.Request.Props);
    }

    [Theory]
    [InlineData("""{"store":"abc"}""", "name")]
    [InlineData("""{"name":"page_view","store":"abc"}""", "name")]
    [InlineData("""{"name":"app_opened"}""", "store")]
    [InlineData("""{"name":"app_opened","store":"ABC/../x"}""", "store")]
    [InlineData("""{"name":"app_opened","store":"abc","user":"a234567890123456789012345678901234567890b"}""", "user")]
    [InlineData("""{"name":"settings_saved","store":"abc"}""", "after")]
    [InlineData("""{"name":"app_opened","store":"abc","shop":{"domain":"a.com","mode":"all"}}""", "mode")]
    [InlineData("""{"name":"app_opened","store":"abc","shop":{"mode":"full"}}""", "domain")]
    [InlineData("""[1,2]""", "json")]
    [InlineData("""{"name":""", "json")]
    public void Wrong_requests_are_refused_with_the_reason(string json, string reason) => Assert.Equal(reason, Parse(json).Error);

    [Fact]
    public void Only_the_props_of_the_plan_are_kept()
    {
        var r = Parse("""{"name":"settings_viewed","store":"abc","props":{"ready":false,"email":"owner@shop.com","extra":1}}""");
        Assert.Equal("""{"ready":false}""", r.Request!.Props.ToJsonString());
    }

    [Theory]
    [InlineData("""{"reason":"synonyms"}""", """{"reason":"synonyms"}""")]
    [InlineData("""{"reason":"anything"}""", "{}")]
    [InlineData("""{"reason":true}""", "{}")]
    public void A_failed_save_keeps_a_known_reason_only(string props, string kept) =>
        Assert.Equal(kept, Parse($$"""{"name":"settings_save_failed","store":"abc","props":{{props}}}""").Request!.Props.ToJsonString());

    [Fact]
    public void A_mode_change_keeps_known_modes()
    {
        var r = Parse("""{"name":"analytics_mode_changed","store":"abc","props":{"from":"counts","to":"full"}}""");
        Assert.Equal("""{"from":"counts","to":"full"}""", r.Request!.Props.ToJsonString());
    }

    [Fact]
    public void The_store_block_is_read_and_the_domain_becomes_a_host()
    {
        var r = Parse("""{"name":"app_installed","store":"abc","shop":{"domain":"https://Shop.Example.com/","key":"k-1","mode":" Full ","sample":0.5}}""");
        Assert.Equal(new AdminStoreInfo("shop.example.com", "k-1", "full", 0.5), r.Request!.Store);
    }

    [Theory]
    [InlineData("shop.example.com", "shop.example.com")]
    [InlineData("https://shop.example.com/path?q", "shop.example.com")]
    [InlineData(" WWW.Shop.com ", "www.shop.com")]
    [InlineData("", null)]
    [InlineData("not a host", null)]
    public void Domains_are_read_as_hosts(string domain, string? host) => Assert.Equal(host, AdminParse.HostOf(domain));
}

public sealed class SettingsSnapshotTests
{
    private const string Settings = """
        {"FiltersViewModels":[{"Text":"Material","IsChecked":true},{"Text":"Size","IsChecked":false},{"Text":"Color","IsChecked":false}],
         "RangesViewModels":[{"Text":"Price","IsChecked":true},{"Text":"Width","IsChecked":false}],
         "SortingValue":"featured","On":true,"StorefrontToken":"tok","TokenExpires":1800000000,"storefront_token":"x",
         "SearchSynonyms":"sofa, couch\n\n tv , television \n","AnalyticsMode":"counts","AnalyticsKey":"k-1"}
        """;

    private static JsonObject Obj(string json) => JsonNode.Parse(json)!.AsObject();

    [Fact]
    public void Credentials_never_stay_in_a_snapshot()
    {
        var clean = SettingsSnapshot.Clean(Obj(Settings));
        Assert.False(clean.ContainsKey("StorefrontToken"));
        Assert.False(clean.ContainsKey("TokenExpires"));
        Assert.False(clean.ContainsKey("storefront_token"));
        Assert.True(clean.ContainsKey("AnalyticsKey")); // names the store to the ingest, not a credential
        Assert.Equal("featured", (string?)clean["SortingValue"]);
    }

    [Fact]
    public void Cleaning_does_not_change_the_settings_it_was_given()
    {
        var original = Obj(Settings);
        _ = SettingsSnapshot.Clean(original);
        Assert.True(original.ContainsKey("StorefrontToken"));
    }

    [Fact]
    public void Changed_lists_the_fields_that_differ()
    {
        var before = Obj(Settings);
        var after = Obj(Settings.Replace("""{"Text":"Material","IsChecked":true}""", """{"Text":"Material","IsChecked":false}""", StringComparison.Ordinal)
            .Replace("\"tok\"", "\"renewed\"", StringComparison.Ordinal));
        Assert.Equal(["FiltersViewModels"], SettingsSnapshot.Changed(SettingsSnapshot.Clean(before), SettingsSnapshot.Clean(after)));
    }

    [Fact]
    public void A_field_that_appeared_or_went_is_a_change_and_a_first_save_changes_everything()
    {
        var before = Obj("""{"On":false,"SortingValue":"featured"}""");
        var after = Obj("""{"On":false,"AnalyticsMode":"full"}""");
        Assert.Equal(["AnalyticsMode", "SortingValue"], SettingsSnapshot.Changed(before, after));
        Assert.Equal(["AnalyticsMode", "On"], SettingsSnapshot.Changed(null, after));
    }

    [Fact]
    public void The_summary_of_a_save()
    {
        var summary = SettingsSnapshot.Summary(SettingsSnapshot.Clean(Obj(Settings)));
        Assert.Equal("""{"on":true,"hidden_facets":2,"ranges":["Price"],"sorting":"featured","synonym_groups":2}""", summary.ToJsonString());
    }

    [Fact]
    public void The_summary_of_an_odd_file_does_not_throw()
    {
        var summary = SettingsSnapshot.Summary(Obj("""{"FiltersViewModels":"x","RangesViewModels":[1,{"Text":5}],"On":"yes"}"""));
        Assert.Equal("""{"on":false,"hidden_facets":0,"ranges":[],"sorting":null,"synonym_groups":0}""", summary.ToJsonString());
    }
}

public sealed class UserHashTests
{
    private static readonly byte[] Key = Encoding.UTF8.GetBytes("a test key that is long enough");

    [Fact]
    public void Same_user_same_hash_and_never_the_id_itself()
    {
        var hash = UserHash.Of(Key, "abc", "42");
        Assert.Equal(hash, UserHash.Of(Key, "abc", "42"));
        Assert.Matches("^[0-9a-f]{64}$", hash);
    }

    [Fact]
    public void Another_user_another_store_or_another_key_gives_another_hash()
    {
        var hash = UserHash.Of(Key, "abc", "42");
        Assert.NotEqual(hash, UserHash.Of(Key, "abc", "43"));
        Assert.NotEqual(hash, UserHash.Of(Key, "abd", "42"));
        Assert.NotEqual(hash, UserHash.Of(Encoding.UTF8.GetBytes("another key, also long enough"), "abc", "42"));
    }
}
