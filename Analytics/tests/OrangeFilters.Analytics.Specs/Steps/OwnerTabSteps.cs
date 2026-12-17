using System.Globalization;
using System.Text.RegularExpressions;
using OrangeFilters.Analytics.Reports;
using OrangeFilters.Analytics.Specs.Support;
using Reqnroll;
using Xunit;

namespace OrangeFilters.Analytics.Specs.Steps;

/// <summary>
/// The data side of the store owner's Analytics tab (task 5.4), features/console-reports.feature. The tab knows the store
/// only by the store_hash of the app's session; OwnerReports reads with the of_read login, as FilterApp.Web will.
/// </summary>
[Binding]
public sealed partial class OwnerTabSteps(ScreenWorld screens)
{
    [When(@"^владелец магазина ""([^""]*)"" открывает вкладку «Analytics» на экране ""([^""]*)"" за ""([^""]*)""$")]
    public async Task ВладелецОткрываетВкладку(string storeHash, string screen, string day)
    {
        var date = DateOnly.Parse(day, CultureInfo.InvariantCulture);
        var page = await new OwnerReports(screens.Queries).PageAsync(storeHash, screen, date, date, null, DateTimeOffset.UtcNow);
        await screens.ShowOwnerAsync(page?.Report);
    }

    [Then(@"^во вкладке обзор магазина ""([^""]*)"" на английском, показов списков (\d+)$")]
    public void ОбзорНаАнглийском(string store, int views)
    {
        var overview = Assert.IsType<OverviewReport>(screens.Shown);
        Assert.Equal(store + ".com", overview.Store.Domain);
        Assert.Equal(views, overview.Days.Sum(d => d.ListViews));
        Assert.Equal("Overview", screens.Page.QuerySelector("h1")?.TextContent);
        Assert.DoesNotMatch(Cyrillic(), screens.Page.Body!.TextContent);
    }

    [Then(@"^данных магазина ""([^""]*)"" во вкладке нет$")]
    public void ДанныхМагазинаНет(string other)
    {
        Assert.NotEqual(other + ".com", Assert.IsType<OverviewReport>(screens.Shown).Store.Domain);
        Assert.DoesNotContain(other, screens.Page.DocumentElement.OuterHtml, StringComparison.Ordinal);
    }

    [Then(@"^вкладка пуста$")]
    public void ВкладкаПуста() => Assert.Null(screens.Shown);

    [GeneratedRegex("[А-Яа-яЁё]")]
    private static partial Regex Cyrillic();
}
