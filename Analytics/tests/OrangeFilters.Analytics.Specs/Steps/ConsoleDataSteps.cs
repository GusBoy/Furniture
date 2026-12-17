using System.Net;
using OrangeFilters.Analytics.Specs.Support;
using Reqnroll;
using Xunit;

namespace OrangeFilters.Analytics.Specs.Steps;

/// <summary>
/// Deleting data from the console (task 5.3): the admin signs in, the clock moves on, and the forms on a store's "Данные" page are
/// sent as a browser sends them. What is in the database before and after is <see cref="DeletionSteps"/>' part.
/// </summary>
[Binding]
public sealed class ConsoleDataSteps(ConsoleWorld console, IngestWorld ingest)
{
    private const string Admin = "gus";

    [Given(@"^администратор вошёл в консоль меньше 10 минут назад$")]
    public Task SignedInRecentlyAsync() => SignedInAgoAsync(TimeSpan.FromMinutes(9));

    [Given(@"^администратор вошёл в консоль 2 часа назад$")]
    public Task SignedInTwoHoursAgoAsync() => SignedInAgoAsync(TimeSpan.FromHours(2));

    private async Task SignedInAgoAsync(TimeSpan ago)
    {
        await console.CreateAdminAsync(Admin);
        await console.SignInAsync(Admin);
        Assert.Equal("/stores", (await console.FollowAsync()).RequestMessage!.RequestUri!.AbsolutePath);
        console.Clock.Advance(ago);
    }

    [When(@"^он удаляет данные посетителя ""([^""]*)"" магазина ""([^""]*)""$")]
    public Task DeletesVisitorAsync(string visitor, string store) => console.SubmitAsync(DataPage(store),
        new Dictionary<string, string> { ["VisitorId"] = DeletionSteps.Visitor(visitor).ToString() }, form: "form[data-form='visitor']");

    [When(@"^он удаляет все данные магазина ""([^""]*)"" с подтверждением$")]
    public async Task DeletesStoreDataAsync(string store)
    {
        await DeletesStoreDataAsync(store, $"{store}.com");
        // the console comes back to the page and says what went
        Assert.True(ConsoleWorld.IsRedirect(console.LastResponse), $"the deletion answered {(int)console.LastResponse.StatusCode}");
        await console.FollowAsync();
        Assert.Equal(DataPage(store), console.LastResponse.RequestMessage!.RequestUri!.AbsolutePath);
        Assert.NotNull(console.LastPage.QuerySelector("[data-done='store']"));
    }

    [When(@"^он удаляет все данные магазина ""([^""]*)"", но в подтверждении пишет ""([^""]*)""$")]
    public Task DeletesStoreDataAsync(string store, string typed) => console.SubmitAsync(DataPage(store),
        new Dictionary<string, string> { ["Confirm"] = typed }, form: "form[data-form='store']");

    [Then(@"^консоль просит войти снова$")]
    public async Task AsksToSignInAgainAsync()
    {
        Assert.True(ConsoleWorld.IsRedirect(console.LastResponse), $"answered {(int)console.LastResponse.StatusCode}");
        var to = new Uri(new Uri("https://localhost"), console.LastResponse.Headers.Location!);
        Assert.Equal("/account/login", to.AbsolutePath);
        var back = Uri.EscapeDataString(DataPage(ingest.StoreIds.Keys.Single()));
        Assert.Contains($"ReturnUrl={back}", to.Query, StringComparison.Ordinal);
        // the sign-in page says why it is asked again
        await console.FollowAsync();
        Assert.NotNull(console.LastPage.QuerySelector("[data-note='fresh']"));
        // and a new sign-in comes back to the page
        await console.SignInAsync(Admin, console.LastResponse.RequestMessage!.RequestUri!.PathAndQuery);
        Assert.Equal(DataPage(ingest.StoreIds.Keys.Single()), console.LastResponse.Headers.Location?.OriginalString);
    }

    [Then(@"^консоль просит ввести адрес магазина$")]
    public void AsksForTheDomain()
    {
        Assert.Equal(HttpStatusCode.OK, console.LastResponse.StatusCode);
        Assert.NotNull(console.LastPage.QuerySelector("form[data-form='store'] [data-error='confirm']"));
    }

    private string DataPage(string store) => $"/stores/{ingest.StoreIds[store]}/data";
}
