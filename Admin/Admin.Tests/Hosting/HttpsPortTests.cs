using Admin.Hosting;
using Microsoft.Extensions.Configuration;

namespace Admin.Tests.Hosting;

public sealed class HttpsPortTests
{
    private static IConfiguration Config(params (string Key, string Value)[] values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values.ToDictionary(v => v.Key, v => (string?)v.Value)).Build();

    [Fact]
    public void Without_a_setting_the_port_is_443() => Assert.Equal(443, AdminHosting.HttpsPort(Config()));

    [Fact]
    public void Https_port_wins_over_the_iis_port() =>
        Assert.Equal(8443, AdminHosting.HttpsPort(Config(("HTTPS_PORT", "8443"), ("ANCM_HTTPS_PORT", "44300"))));

    [Fact]
    public void The_iis_port_is_used_when_set() => Assert.Equal(44300, AdminHosting.HttpsPort(Config(("ANCM_HTTPS_PORT", "44300"))));

    [Fact]
    public void The_first_of_several_https_ports_is_used() => Assert.Equal(5001, AdminHosting.HttpsPort(Config(("HTTPS_PORTS", "5001;5002"))));

    [Theory]
    [InlineData("abc")]
    [InlineData("0")]
    [InlineData("70000")]
    [InlineData("-1")]
    public void A_broken_value_falls_back_to_443(string value) => Assert.Equal(443, AdminHosting.HttpsPort(Config(("HTTPS_PORT", value))));
}
