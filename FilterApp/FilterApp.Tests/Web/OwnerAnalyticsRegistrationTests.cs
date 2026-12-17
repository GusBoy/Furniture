using FilterApp.Web.Analytics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FilterApp.Tests.Web;

/// <summary>The owner tab reads analytics only when the app has the read-only connection string (task 5.4).</summary>
public sealed class OwnerAnalyticsRegistrationTests
{
    private static IOwnerAnalytics Resolve(string? connection)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:AnalyticsRead"] = connection })
            .Build();
        var services = new ServiceCollection().AddSingleton(TimeProvider.System).AddOwnerAnalytics(configuration).BuildServiceProvider();
        return services.GetRequiredService<IOwnerAnalytics>();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Without_a_connection_string_the_tab_is_not_connected(string? connection) =>
        Assert.False(Resolve(connection).IsConnected);

    [Fact]
    public void With_a_connection_string_the_tab_reads_PostgreSQL() =>
        Assert.True(Resolve("Host=analytics.invalid;Username=analytics_read;Database=analytics").IsConnected);
}
