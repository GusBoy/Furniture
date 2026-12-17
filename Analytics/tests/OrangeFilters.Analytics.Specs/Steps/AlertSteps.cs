using System.Net;
using OrangeFilters.Analytics.Partitions;
using OrangeFilters.Analytics.Specs.Support;
using Reqnroll;
using Xunit;

namespace OrangeFilters.Analytics.Specs.Steps;

/// <summary>Steps of features/alerts.feature (task 3.5).</summary>
[Binding]
public sealed class AlertSteps(IngestWorld ingest, JobsWorld jobs)
{
    [Given(@"^секции этого и следующего месяца есть$")]
    public async Task СекцииЕсть()
    {
        var month = MonthPartition.MonthOf(ingest.Clock.GetUtcNow());
        await Database.ExecAsync(MonthPartition.CreateSql(month));
        await Database.ExecAsync(MonthPartition.CreateSql(month.AddMonths(1)));
    }

    [Given(@"^от магазина ""([^""]*)"" было событие (\d+) ч назад$")]
    public async Task БылоСобытие(string store, int hours) =>
        await EventScript.InsertAsync(EventScript.Session(ingest.StoreIds[store], Guid.NewGuid(), Guid.NewGuid(),
            ingest.Clock.GetUtcNow().AddHours(-hours), "list_view Sofas", jobs.Category));

    [Given(@"^ночная задача прошла (\d+) ч назад$")]
    public async Task НочнаяЗадачаПрошла(int hours)
    {
        var at = ingest.Clock.GetUtcNow().AddHours(-hours);
        await Database.ExecAsync($"INSERT INTO analytics.job_run (job, started_at, finished_at, ok, run_for) VALUES ('nightly', '{at.AddMinutes(-1):O}', '{at:O}', true, DATE '{at:yyyy-MM-dd}')");
    }

    [Then(@"^/health/alerts отвечает ""([^""]*)""$")]
    public async Task ТревогНет(string text)
    {
        var (status, body) = await AlertsAsync();
        Assert.Equal((HttpStatusCode.OK, text), (status, body));
    }

    [Then(@"^/health/alerts отвечает тревогой ""([^""]*)""$")]
    public async Task Тревога(string alert)
    {
        var (status, body) = await AlertsAsync();
        Assert.Equal(HttpStatusCode.ServiceUnavailable, status);
        Assert.Equal($"тревоги: {alert}", body);
    }

    private async Task<(HttpStatusCode, string)> AlertsAsync()
    {
        using var client = ingest.Factory.CreateClient();
        using var response = await client.GetAsync(new Uri("/health/alerts", UriKind.Relative));
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }
}
