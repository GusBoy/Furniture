using System.Globalization;
using System.Net;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DotNet.Testcontainers.Containers;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using OrangeFilters.Analytics.Ingest;
using OrangeFilters.Analytics.Partitions;
using OrangeFilters.Analytics.Specs.Support;
using OrangeFilters.Analytics.Stores;
using OrangeFilters.Analytics.Writing;
using Reqnroll;
using Xunit;

namespace OrangeFilters.Analytics.Specs.Steps;

/// <summary>Steps of features/ingest.feature, one method per scenario line.</summary>
[Binding]
public sealed partial class IngestSteps(IngestWorld world)
{
    private const string Origin = "https://orange5.com";
    private const string Key = "k-orange5";
    private long _droppedBefore;
    private PostgresException? _denied;

    // ---------- stores and time ----------

    [Given(@"^магазин ""([^""]*)"" с доменом ""([^""]*)"" и ключом ""([^""]*)"" в режиме ""([^""]*)""$")]
    public async Task МагазинСДоменомИКлючом(string store, string domain, string key, string mode)
    {
        var id = world.StoreIds.Count + 1;
        world.StoreIds[store] = id;
        var host = new Uri(domain).Host;
        await Database.ExecAsync($"INSERT INTO analytics.store (store_id, domain, store_hash, ingest_key, mode) VALUES ({id}, '{host}', '{store}', '{key}', '{mode}')");
    }

    [Given(@"^магазин ""([^""]*)"" переведён в режим ""([^""]*)""$")]
    public async Task МагазинПереведёнВРежим(string store, string mode)
    {
        world.EnsureStarted(); // the service already knows the store in its old mode
        await Database.ExecAsync($"UPDATE analytics.store SET mode = '{mode}' WHERE store_id = {world.StoreIds[store]}");
    }

    [Given(@"^прошло (\d+) минут$")]
    public async Task ПрошлоМинут(int minutes)
    {
        var stores = world.Services.GetRequiredService<StoreDirectory>();
        var before = stores.Version;
        world.Clock.Advance(TimeSpan.FromMinutes(minutes));
        var until = DateTime.UtcNow.AddSeconds(5);
        while (stores.Version == before && DateTime.UtcNow < until) await Task.Delay(20);
        Assert.NotEqual(before, stores.Version);
    }

    [Given(@"^сегодня ""([^""]*)""$")]
    public void Сегодня(string date) =>
        world.Clock.SetUtcNow(DateTimeOffset.Parse(date + "T09:00:00Z", CultureInfo.InvariantCulture));

    [Given(@"^сегодня ""([^""]*)"" и секции ""([^""]*)"" нет$")]
    public async Task СегодняИСекцииНет(string date, string missing)
    {
        Сегодня(date);
        world.PartitionJobEnabled = false; // nobody creates partitions in this scenario
        var month = MonthPartition.MonthOf(world.Clock.GetUtcNow());
        Assert.NotEqual(missing, MonthPartition.Name(month));
        await Database.ExecAsync(MonthPartition.CreateSql(month));
    }

    // ---------- batches ----------

    [When(@"^с ""([^""]*)"" приходит пачка с ключом ""([^""]*)"" из (\d+) событи(?:е|я|й) ""([^""]*)""$")]
    public Task ПриходитПачка(string origin, string key, int count, string name) =>
        world.PostAsync(origin, world.Batch(key, count, name).ToJsonString());

    [When(@"^с ""([^""]*)"" приходит пачка с ключом ""([^""]*)"" и vid ""([^""]*)"" из (\d+) событи(?:е|я|й) ""([^""]*)""$")]
    public Task ПриходитПачкаСVid(string origin, string key, string vid, int count, string name) =>
        world.PostAsync(origin, world.Batch(key, count, name, vid: vid).ToJsonString());

    [When(@"^с ""([^""]*)"" приходит пачка от IP ""([^""]*)"" с User-Agent телефона$")]
    public Task ПриходитПачкаОтIp(string origin, string ip) =>
        world.PostAsync(origin, world.Batch(Key, 1).ToJsonString(), IngestWorld.PhoneUserAgent, forwardedFor: ip);

    [When(@"^с ""([^""]*)"" приходит пачка размером (\d+) КБ$")]
    public Task ПриходитБольшаяПачка(string origin, int kilobytes)
    {
        var batch = world.Batch(Key, 1);
        batch["pad"] = new string('x', kilobytes * 1024);
        return world.PostAsync(origin, batch.ToJsonString());
    }

    [When(@"^с ""([^""]*)"" приходит пачка из (\d+) событи(?:е|я|й)$")]
    public Task ПриходитПачкаИзСобытий(string origin, int count) => world.PostAsync(origin, world.Batch(Key, count).ToJsonString());

    [When(@"^с ""([^""]*)"" приходит пачка с версией схемы sv = (\d+)$")]
    public Task ПриходитПачкаСВерсией(string origin, int version)
    {
        var batch = world.Batch(Key, 1);
        batch["sv"] = version;
        return world.PostAsync(origin, batch.ToJsonString());
    }

    [When(@"^с ""([^""]*)"" приходит пачка из (\d+) событий, одно с именем ""([^""]*)""$")]
    public Task ПриходитПачкаСЧужимСобытием(string origin, int count, string name)
    {
        var batch = world.Batch(Key, count);
        ((JsonObject)batch["e"]![0]!)["n"] = name;
        return world.PostAsync(origin, batch.ToJsonString());
    }

    [When(@"^с ""([^""]*)"" приходит пачка от User-Agent известного бота$")]
    public Task ПриходитПачкаОтБота(string origin) => world.PostAsync(origin, world.Batch(Key, 1).ToJsonString(), IngestWorld.BotUserAgent);

    [When(@"^с ""([^""]*)"" приходит событие ""([^""]*)"" со значением длиной (\d+) символов$")]
    public Task ПриходитДлинноеЗначение(string origin, string name, int length)
    {
        var batch = world.Batch(Key, 0);
        batch["e"] = new JsonArray(world.Event(name, 0, new string('a', length)));
        return world.PostAsync(origin, batch.ToJsonString());
    }

    [When(@"^с ""([^""]*)"" дважды за минуту приходит пачка с bid ""([^""]*)"" из (\d+) событий$")]
    public async Task ДваждыПриходитПачка(string origin, string bid, int count)
    {
        var body = world.Batch(Key, count, bid: bid).ToJsonString();
        await world.PostAsync(origin, body);
        world.Clock.Advance(TimeSpan.FromSeconds(30));
        await world.PostAsync(origin, body);
    }

    [When(@"^с одного IP с ключом ""([^""]*)"" приходит (\d+) пачк(?:а|и|ек) за минуту$")]
    public async Task ПриходятПачкиСОдногоIp(string key, int batches)
    {
        for (var i = 0; i < batches; i++)
            await world.PostAsync(Origin, world.Batch(key, 1, seqFrom: i).ToJsonString(), forwardedFor: "198.51.100.20");
    }

    [When(@"^приходит (\d+) пачек по (\d+) событий$")]
    public async Task ПриходятПачки(int batches, int events)
    {
        world.Durations.Clear();
        world.Responses.Clear();
        for (var i = 0; i < batches; i++) await world.PostAsync(Origin, world.Batch(Key, events).ToJsonString());
    }

    [When(@"^приходит пачка из (\d+) событий$")]
    public async Task ПриходитПачкаВПереполненнуюОчередь(int events)
    {
        _droppedBefore = world.Measured("events_dropped");
        await world.PostAsync(Origin, world.Batch(Key, events).ToJsonString());
    }

    // ---------- answers ----------

    [Then(@"^ответ 204 без тела$")]
    public async Task Ответ204БезТела()
    {
        Assert.Equal(HttpStatusCode.NoContent, world.LastResponse.StatusCode);
        Assert.Empty(await world.LastResponse.Content.ReadAsByteArrayAsync());
    }

    [Then(@"^ответ 204$")]
    public void Ответ204() => Assert.Equal(HttpStatusCode.NoContent, world.LastResponse.StatusCode);

    [Then(@"^все ответы 204$")]
    public void ВсеОтветы204() => Assert.All(world.Responses, r => Assert.Equal(HttpStatusCode.NoContent, r.StatusCode));

    [Then(@"^все ответы 204 приходят быстрее (\d+) мс$")]
    public void ВсеОтветыБыстрее(int ms)
    {
        ВсеОтветы204();
        Assert.All(world.Durations, d => Assert.True(d < TimeSpan.FromMilliseconds(ms), $"ответ за {d.TotalMilliseconds:F0} мс"));
    }

    // ---------- what was written ----------

    [Then(@"^в analytics.event записано (\d+) событи(?:е|я|й) магазина ""([^""]*)""$")]
    public async Task ЗаписаноСобытийМагазина(int count, string store)
    {
        await world.WaitWrittenAsync();
        Assert.Equal(count, await Database.ScalarAsync<long>("SELECT count(*) FROM analytics.event WHERE store_id = @s", ("s", world.StoreIds[store])));
    }

    [Then(@"^в analytics.event нет событий магазина ""([^""]*)""$")]
    public async Task НетСобытийМагазина(string store)
    {
        await world.WaitWrittenAsync();
        Assert.Equal(0, world.Measured("events_accepted"));
        Assert.Equal(0L, await Database.ScalarAsync<long>("SELECT count(*) FROM analytics.event WHERE store_id = @s", ("s", world.StoreIds[store])));
    }

    [Then(@"^в analytics.event записано (\d+) событи(?:е|я|й)$")]
    [Then(@"^записано событий: (\d+)$")]
    public async Task ЗаписаноСобытий(int count)
    {
        await world.WaitWrittenAsync();
        Assert.Equal(count, await Database.ScalarAsync<long>("SELECT count(*) FROM analytics.event"));
    }

    [Then(@"^событие записано с пустыми visitor_id и session_id$")]
    public async Task СобытиеБезId()
    {
        await world.WaitWrittenAsync();
        Assert.Equal(1L, await Database.ScalarAsync<long>("SELECT count(*) FROM analytics.event"));
        Assert.Equal(1L, await Database.ScalarAsync<long>("SELECT count(*) FROM analytics.event WHERE visitor_id IS NULL AND session_id IS NULL"));
    }

    [Then(@"^событие записано с устройством ""([^""]*)""$")]
    public async Task СобытиеСУстройством(string device)
    {
        await world.WaitWrittenAsync();
        var expected = (short)Enum.Parse<Device>(device, ignoreCase: true);
        Assert.Equal(expected, await Database.ScalarAsync<short>("SELECT device FROM analytics.event LIMIT 1"));
    }

    [Then(@"^ни в одной колонке и в props нет ""([^""]*)"" и строки User-Agent$")]
    public async Task НетIpИUserAgent(string ip)
    {
        var rows = await Database.ColumnAsync("SELECT row_to_json(e)::text FROM analytics.event e");
        Assert.NotEmpty(rows);
        Assert.All(rows, row =>
        {
            Assert.DoesNotContain(ip, row, StringComparison.Ordinal);
            Assert.DoesNotContain("iPhone", row, StringComparison.Ordinal);
            Assert.DoesNotContain("Mozilla", row, StringComparison.Ordinal);
        });
    }

    [Then(@"^записанное значение длиной (\d+) символов$")]
    public async Task ЗаписанноеЗначениеДлиной(int length)
    {
        await world.WaitWrittenAsync();
        Assert.Equal(length, await Database.ScalarAsync<int>("SELECT length(value) FROM analytics.event LIMIT 1"));
    }

    [Then(@"^записаны события первых (\d+) пачек$")]
    public async Task ЗаписаныПервыеПачки(int batches)
    {
        await world.WaitWrittenAsync();
        var seqs = (await Database.ColumnAsync("SELECT seq FROM analytics.event ORDER BY seq")).Select(int.Parse).ToList();
        Assert.Equal(Enumerable.Range(0, batches), seqs);
    }

    // ---------- database down, queue, stop ----------

    [Given(@"^PostgreSQL остановлен$")]
    public async Task PostgreSqlОстановлен()
    {
        world.EnsureStarted();
        await world.PostAsync(Origin, "{}"); // the first request warms the service up; it is dropped
        await Database.Container.PauseAsync();
    }

    [When(@"^PostgreSQL снова доступен$")]
    public Task PostgreSqlСноваДоступен() => Database.Container.UnpauseAsync();

    [Then(@"^через (\d+) секунд в analytics.event записано (\d+) событий$")]
    public async Task ЧерезСекундЗаписано(int seconds, int count)
    {
        var until = DateTime.UtcNow.AddSeconds(seconds);
        long written = 0;
        while (DateTime.UtcNow < until)
        {
            written = await Database.ScalarAsync<long>("SELECT count(*) FROM analytics.event");
            if (written >= count) break;
            await Task.Delay(250);
        }
        Assert.Equal(count, written);
    }

    [Given(@"^в очереди записи ([\d  ]+) событий$")]
    public async Task ВОчередиСобытий(string countText)
    {
        var count = int.Parse(WhiteSpace().Replace(countText, ""), CultureInfo.InvariantCulture);
        var queue = world.Services.GetRequiredService<EventQueue>();
        var store = world.Services.GetRequiredService<StoreDirectory>().Find(Key)!;
        var row = new EventRow
        {
            StoreId = store.StoreId, ReceivedAt = world.Clock.GetUtcNow(), PageViewId = Guid.NewGuid(), Seq = 0, Name = "filter_apply",
            PageType = 1, Device = 3, ClientVersion = "1.0.0", Props = "{}",
        };
        if (Database.Container.State != TestcontainersStates.Paused)
        {
            // the database is up: the writer may write them at once, or the stop has to
            for (var i = 0; i < count; i++) queue.Enqueue(row);
            return;
        }
        // the writer takes a batch out of the queue as soon as there is one and then waits for the database; fill up again behind it
        for (var round = 0; round < 3; round++)
        {
            while (queue.Count < count) queue.Enqueue(row);
            await Task.Delay(400);
        }
        Assert.Equal(count, queue.Count);
    }

    [Then(@"^метрика events_dropped выросла на (\d+)$")]
    public void МетрикаВыросла(int by) => Assert.Equal(by, world.Measured("events_dropped") - _droppedBefore);

    [When(@"^служба останавливается$")]
    public Task СлужбаОстанавливается() => world.StopServiceAsync();

    [Then(@"^до выхода в analytics.event записаны все (\d+) событий$")]
    public async Task ЗаписаныВсе(int count)
    {
        Assert.True(world.Stopped);
        Assert.Equal(count, await Database.ScalarAsync<long>("SELECT count(*) FROM analytics.event"));
    }

    // ---------- partitions and health ----------

    [When(@"^отработала задача секций$")]
    public async Task ОтработалаЗадачаСекций() => Assert.True(await world.Services.GetRequiredService<PartitionJob>().RunOnceAsync(CancellationToken.None));

    [Then(@"^существуют секции (.*)$")]
    public async Task СуществуютСекции(string list)
    {
        var names = await Database.ColumnAsync("SELECT c.relname FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace WHERE n.nspname = 'analytics'");
        foreach (Match m in Quoted().Matches(list)) Assert.Contains(m.Groups[1].Value, names);
    }

    [Then(@"^секция DEFAULT пуста$")]
    public async Task СекцияDefaultПуста() => Assert.Equal(0L, await Database.ScalarAsync<long>("SELECT count(*) FROM analytics.event_default"));

    [Then(@"^/health/ready отвечает ""([^""]*)""$")]
    public async Task HealthReady(string text)
    {
        using var client = world.Factory.CreateClient();
        using var response = await client.GetAsync(new Uri("/health/ready", UriKind.Relative));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(text, await response.Content.ReadAsStringAsync());
    }

    [Then(@"^/health/ready отвечает ""([^""]*)"" с причиной ""([^""]*)""$")]
    public async Task HealthReadyНет(string text, string reason)
    {
        using var client = world.Factory.CreateClient();
        using var response = await client.GetAsync(new Uri("/health/ready", UriKind.Relative));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal($"{text}: {reason}", await response.Content.ReadAsStringAsync());
    }

    // ---------- roles ----------

    [When(@"^под ролью (\w+) выполняется ""([^""]*)""$")]
    public async Task ПодРолью(string role, string sql)
    {
        var login = role switch { "analytics_app" => "of_ingest", "analytics_jobs" => "of_jobs", _ => throw new ArgumentException(role) };
        _denied = await Assert.ThrowsAsync<PostgresException>(() => Database.ExecAsync(sql, Database.As(login)));
    }

    [Then(@"^PostgreSQL отвечает отказом в доступе$")]
    public void ОтказВДоступе() => Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, _denied?.SqlState);

    [GeneratedRegex(@"\s")]
    private static partial Regex WhiteSpace();

    [GeneratedRegex("\"([^\"]+)\"")]
    private static partial Regex Quoted();
}
