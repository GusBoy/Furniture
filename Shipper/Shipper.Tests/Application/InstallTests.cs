using Microsoft.Extensions.Logging.Abstractions;
using Shipper.Application.Install;
using Shipper.Tests.Fakes;

namespace Shipper.Tests.Application;

public sealed class InstallTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly OAuthCallback Callback = new("code1", "store_v2_default", "stores/abc123");

    private readonly FakeOAuth oauth = new();
    private readonly InMemoryInstallations installations = new();
    private readonly RecordingCarrier carrier = new();

    private InstallShipper Install() =>
        new(oauth, installations, carrier, Opt.Of(Sites.Furniture()), NullLogger<InstallShipper>.Instance);

    [Fact]
    public async Task Install_saves_the_store_and_registers_the_carrier()
    {
        var result = await Install().HandleAsync(Callback, Ct);

        var installed = Assert.IsType<InstallResult.Installed>(result);
        Assert.Equal(new StoreSession(StoreHash.Parse("abc123"), "42", "owner@example.com"), installed.Session);
        Assert.Equal(
            new Installation(StoreHash.Parse("abc123"), "42", "owner@example.com", "token-code1"),
            installations.Saved["abc123"]);
        Assert.Equal([("abc123", "token-code1", Sites.FurnitureCarrier)], carrier.Calls);
    }

    [Fact]
    public async Task A_refused_code_or_a_bad_context_installs_nothing()
    {
        oauth.Respond = _ => null;
        Assert.IsType<InstallResult.Refused>(await Install().HandleAsync(Callback, Ct));

        oauth.Respond = c => new OAuthGrant(FakeOAuth.ClientId, "t", "not a store/../x", "42", null);
        Assert.IsType<InstallResult.Refused>(await Install().HandleAsync(Callback, Ct));

        Assert.Empty(installations.Saved);
        Assert.Empty(carrier.Calls);
    }

    [Fact]
    public async Task A_carrier_that_could_not_be_registered_is_reported_but_the_install_is_kept()
    {
        carrier.Accepts = false;

        var result = await Install().HandleAsync(Callback, Ct);

        Assert.IsType<InstallResult.CarrierNotConnected>(result);
        Assert.True(installations.Saved.ContainsKey("abc123"));
    }

    [Fact]
    public async Task Uninstall_forgets_the_store()
    {
        await Install().HandleAsync(Callback, Ct);

        await new UninstallShipper(installations, NullLogger<UninstallShipper>.Instance)
            .HandleAsync(new StoreSession(StoreHash.Parse("abc123"), "42", "owner@example.com"), Ct);

        Assert.Empty(installations.Saved);
        Assert.Equal(["abc123"], installations.Removed);
    }
}
