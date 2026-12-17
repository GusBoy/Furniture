using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Npgsql;
using NpgsqlTypes;
using OrangeFilters.Analytics.Partitions;

namespace OrangeFilters.Analytics.Specs.Support;

/// <summary>
/// The event generator of the specs (design, decision 16): turns a session written as in the scenarios
/// ("list_view Living Room; filter_apply Color=Grey (34); product_click #5") into the rows the storefront client and the ingest
/// would have written, and inserts them. It keeps the selection as the client does, so a filter with 0 results is followed by
/// zero_results with the whole selection, and a quick removal carries held_ms.
/// </summary>
public static partial class EventScript
{
    public sealed record Row(int StoreId, DateTimeOffset ReceivedAt, Guid? SessionId, Guid PageViewId, int Seq, string Name, int? CategoryId,
        string? Facet, string? Value, int? AfterCount, int? ProductId, int? Position, JsonObject Props);

    /// <summary>The rows of one session: one page view, seq from 1, a second apart from <paramref name="start"/>.</summary>
    public static List<Row> Session(int storeId, Guid sessionId, Guid pageViewId, DateTimeOffset start, string script, Func<string, int> categoryId)
    {
        var rows = new List<Row>();
        var selection = new List<string>();
        int? category = null;
        var at = start;
        void Add(string name, string? facet = null, string? value = null, int? after = null, int? pid = null, int? pos = null, JsonObject? props = null)
        {
            rows.Add(new Row(storeId, at, sessionId, pageViewId, rows.Count + 1, name, category, facet, value, after, pid, pos, props ?? []));
            at = at.AddSeconds(1);
        }
        string Sel() => string.Join('|', selection);

        foreach (var raw in script.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            Match m;
            if ((m = ListView().Match(raw)).Success)
            {
                category = categoryId(m.Groups[1].Value);
                Add("list_view", props: new JsonObject { ["sel"] = Sel(), ["mode"] = "pages" });
            }
            else if ((m = Apply().Match(raw)).Success)
            {
                var (f, v, n) = (m.Groups[1].Value, m.Groups[2].Value, int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture));
                selection.Add($"{f}={v}");
                Add("filter_apply", f, v, n, props: new JsonObject { ["via"] = "box" });
                if (n == 0) Add("zero_results", props: new JsonObject { ["sel"] = Sel(), ["last"] = "filter_apply" });
            }
            else if ((m = Remove().Match(raw)).Success)
            {
                var (f, v) = (m.Groups[1].Value, m.Groups[2].Value);
                selection.Remove($"{f}={v}");
                var props = new JsonObject { ["via"] = "chip" };
                if (m.Groups[3].Success)
                {
                    var held = int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture);
                    props["held_ms"] = held * 1000;
                    at = at.AddSeconds(Math.Max(0, held - 1)); // the removal comes that long after the apply
                }
                Add("filter_remove", f, v, props: props);
            }
            else if ((m = Click().Match(raw)).Success)
            {
                var pid = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                Add("product_click", pid: pid, pos: 1, props: new JsonObject { ["sel"] = Sel(), ["page"] = 1 });
            }
            else if ((m = Leave().Match(raw)).Success)
            {
                Add("list_leave", props: new JsonObject { ["ms"] = 30_000, ["sel"] = Sel(), ["clicked"] = m.Groups[1].Value == "с переходом" });
            }
            else if ((m = Search().Match(raw)).Success)
            {
                Add("search", value: m.Groups[1].Value, props: new JsonObject { ["results"] = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture) });
            }
            else throw new FormatException($"the generator does not know \"{raw}\"");
        }
        return rows;
    }

    /// <summary>Inserts the rows as the superuser, creating the month partitions they need.</summary>
    public static async Task InsertAsync(IEnumerable<Row> rows)
    {
        var list = rows.ToList();
        foreach (var month in list.Select(r => MonthPartition.MonthOf(r.ReceivedAt)).Distinct())
            await Database.ExecAsync(MonthPartition.CreateSql(month));
        await using var connection = new NpgsqlConnection(Database.Superuser);
        await connection.OpenAsync();
        foreach (var r in list)
        {
            await using var cmd = new NpgsqlCommand("""
                INSERT INTO analytics.event (store_id, received_at, client_at, session_id, page_view_id, seq, name, page_type, category_id,
                  facet, value, after_count, product_id, position, device, client_version, props)
                VALUES (@store, @at, @at, @session, @pv, @seq, @name, 1, @cat, @facet, @value, @after, @pid, @pos, 3, 'spec', @props)
                """, connection);
            cmd.Parameters.AddWithValue("store", r.StoreId);
            cmd.Parameters.AddWithValue("at", r.ReceivedAt.ToUniversalTime());
            cmd.Parameters.Add(new NpgsqlParameter("session", NpgsqlDbType.Uuid) { Value = (object?)r.SessionId ?? DBNull.Value });
            cmd.Parameters.AddWithValue("pv", r.PageViewId);
            cmd.Parameters.AddWithValue("seq", r.Seq);
            cmd.Parameters.AddWithValue("name", r.Name);
            cmd.Parameters.Add(new NpgsqlParameter("cat", NpgsqlDbType.Integer) { Value = (object?)r.CategoryId ?? DBNull.Value });
            cmd.Parameters.Add(new NpgsqlParameter("facet", NpgsqlDbType.Text) { Value = (object?)r.Facet ?? DBNull.Value });
            cmd.Parameters.Add(new NpgsqlParameter("value", NpgsqlDbType.Text) { Value = (object?)r.Value ?? DBNull.Value });
            cmd.Parameters.Add(new NpgsqlParameter("after", NpgsqlDbType.Integer) { Value = (object?)r.AfterCount ?? DBNull.Value });
            cmd.Parameters.Add(new NpgsqlParameter("pid", NpgsqlDbType.Integer) { Value = (object?)r.ProductId ?? DBNull.Value });
            cmd.Parameters.Add(new NpgsqlParameter("pos", NpgsqlDbType.Integer) { Value = (object?)r.Position ?? DBNull.Value });
            cmd.Parameters.Add(new NpgsqlParameter("props", NpgsqlDbType.Jsonb) { Value = r.Props.ToJsonString() });
            await cmd.ExecuteNonQueryAsync();
        }
    }

    [GeneratedRegex(@"^list_view (.+)$")]
    private static partial Regex ListView();

    [GeneratedRegex(@"^filter_apply ([^=]+)=(.+) \((\d+)\)$")]
    private static partial Regex Apply();

    [GeneratedRegex(@"^filter_remove ([^=]+)=(.+?)(?: через (\d+) с)?$")]
    private static partial Regex Remove();

    [GeneratedRegex(@"^product_click #(\d+)$")]
    private static partial Regex Click();

    [GeneratedRegex(@"^list_leave (без перехода|с переходом)$")]
    private static partial Regex Leave();

    [GeneratedRegex(@"^search ""([^""]*)"" \((\d+)\)$")]
    private static partial Regex Search();
}
