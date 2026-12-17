using System.Text;
using System.Text.Json.Nodes;
using OrangeFilters.Analytics.Ingest;
using Xunit;

namespace OrangeFilters.Analytics.Tests;

public sealed class BatchParserTests
{
    private static readonly BatchParser Parser = new(TrackingPlan.Load());
    private const string Pv = "0190d5a4-1111-7000-8000-000000000001";
    private const string Bid = "0190d5a4-2222-7000-8000-000000000002";

    private static JsonObject Event(string name = "filter_apply", int q = 1, Action<JsonObject>? more = null)
    {
        var e = new JsonObject { ["n"] = name, ["t"] = 1_800_000_000_000, ["q"] = q, ["pt"] = "category", ["v"] = "1.12.0", ["cat"] = 23 };
        if (name == "filter_apply") { e["f"] = "Color"; e["val"] = "Grey"; e["via"] = "box"; e["after"] = 34; }
        more?.Invoke(e);
        return e;
    }

    private static byte[] Batch(Action<JsonObject>? change = null, params JsonObject[] events)
    {
        var batch = new JsonObject { ["sv"] = 1, ["k"] = "k-orange5", ["pv"] = Pv, ["bid"] = Bid, ["e"] = new JsonArray(events.Length == 0 ? [Event()] : events) };
        change?.Invoke(batch);
        return Encoding.UTF8.GetBytes(batch.ToJsonString());
    }

    [Fact]
    public void Valid_batch_is_read()
    {
        var result = Parser.Parse(Batch());
        Assert.True(result.Accepted, result.Reason);
        var batch = result.Batch!;
        Assert.Equal("k-orange5", batch.Key);
        Assert.Equal(Guid.Parse(Pv), batch.PageView);
        Assert.Equal(Guid.Parse(Bid), batch.BatchId);
        var e = Assert.Single(batch.Events);
        Assert.Equal("filter_apply", e.Name);
        Assert.Equal(1, e.Seq);
        Assert.Equal(23, e.CategoryId);
        Assert.Equal("Grey", e.Fields["val"]!.GetValue<string>());
        Assert.Equal(34, e.Fields["after"]!.GetValue<int>());
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("{}")]
    public void Garbage_is_dropped(string body) => Assert.False(Parser.Parse(Encoding.UTF8.GetBytes(body)).Accepted);

    [Fact]
    public void Unknown_schema_version_drops_the_batch() => Assert.False(Parser.Parse(Batch(b => b["sv"] = 99)).Accepted);

    [Fact]
    public void More_than_50_events_drops_the_batch()
    {
        var events = Enumerable.Range(1, 51).Select(i => Event(q: i)).ToArray();
        Assert.False(Parser.Parse(Batch(null, events)).Accepted);
    }

    [Fact]
    public void Body_over_32_KB_is_dropped()
    {
        var big = Event(more: e => e["val"] = new string('x', 33 * 1024));
        Assert.False(Parser.Parse(Batch(null, big)).Accepted);
    }

    [Fact]
    public void Batch_without_key_or_page_view_is_dropped()
    {
        Assert.False(Parser.Parse(Batch(b => b.Remove("k"))).Accepted);
        Assert.False(Parser.Parse(Batch(b => b["pv"] = "pv-1")).Accepted);
        Assert.False(Parser.Parse(Batch(b => b["bid"] = 5)).Accepted);
    }

    [Fact]
    public void Unknown_event_is_dropped_alone()
    {
        var result = Parser.Parse(Batch(null, Event(q: 1), Event("hack", q: 2)));
        Assert.True(result.Accepted);
        Assert.Equal(["filter_apply"], result.Batch!.Events.Select(e => e.Name));
    }

    [Fact]
    public void Event_without_required_common_field_is_dropped()
    {
        var result = Parser.Parse(Batch(null, Event(q: 1), Event(q: 2, more: e => e.Remove("q"))));
        Assert.Single(result.Batch!.Events);
    }

    [Fact]
    public void Strings_are_cut_to_the_plan_length()
    {
        var result = Parser.Parse(Batch(null, Event(more: e => e["val"] = new string('a', 500))));
        Assert.Equal(200, result.Batch!.Events[0].Fields["val"]!.GetValue<string>().Length);
    }

    [Fact]
    public void Unknown_fields_and_wrong_types_are_dropped()
    {
        var result = Parser.Parse(Batch(null, Event(more: e => { e["ip"] = "203.0.113.7"; e["after"] = "many"; e["via"] = "elsewhere"; })));
        var fields = result.Batch!.Events[0].Fields;
        Assert.False(fields.ContainsKey("ip"));
        Assert.False(fields.ContainsKey("after"));
        Assert.False(fields.ContainsKey("via"));
    }

    [Fact]
    public void Search_terms_are_masked_again_on_the_server()
    {
        var search = Event("search", more: e => { e["term"] = "john@example.com sofa 1234567"; e["results"] = 4; });
        var result = Parser.Parse(Batch(null, search));
        Assert.Equal("[email] sofa [number]", result.Batch!.Events[0].Fields["term"]!.GetValue<string>());
    }

    [Fact]
    public void Visitor_ids_that_are_not_uuids_are_ignored()
    {
        var result = Parser.Parse(Batch(b => { b["vid"] = "v-1"; b["sid"] = "0190d5a4-3333-4000-8000-000000000003"; }));
        Assert.Null(result.Batch!.Visitor);
        Assert.NotNull(result.Batch.Session);
    }
}
