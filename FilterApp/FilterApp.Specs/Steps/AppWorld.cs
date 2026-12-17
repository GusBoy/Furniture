using FilterApp.Application.Install;
using FilterApp.Application.Settings;
using FilterApp.Application.Stores;
using FilterApp.Application.Uninstall;
using FilterApp.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace FilterApp.Specs.Steps;

/// <summary>One scenario's world: the use cases over in-memory doubles. Reqnroll creates one per scenario.</summary>
public sealed class AppWorld
{
    public InMemoryStoreRepository Stores { get; } = new();

    public InMemorySettingsStore Settings { get; } = new();

    public RecordingStorefrontSetup Storefront { get; } = new();

    public FakeOAuthClient OAuth { get; } = new();

    public FakeNotifier Notifier { get; } = new();

    public RecordingAdminEvents Admin { get; } = new();

    /// <summary>Shared across the scenario, like the singleton in the app.</summary>
    public InstallNotificationService Notifications { get; } =
        new(new ManualTimeProvider(new DateTimeOffset(2026, 12, 17, 10, 0, 0, TimeSpan.Zero)));

    public StoreHash Store { get; set; } = StoreHash.Parse("abc123");

    public InstallResult? InstallResult { get; set; }

    public SettingsPage? Page { get; set; }

    public SaveSettingsResult? SaveResult { get; set; }

    public string? TypedSynonyms { get; set; }

    public InstallApp Install() => new(OAuth, Stores, Settings, Storefront, Notifier, Notifications, NullLogger<InstallApp>.Instance, Admin);

    public OpenSettings Open() => new(Stores, Settings, Storefront, Admin);

    public SaveSettings Save() => new(Stores, Settings, Storefront, NullLogger<SaveSettings>.Instance, Admin);

    public UninstallApp Uninstall() => new(Stores, Storefront, NullLogger<UninstallApp>.Instance, Admin);
}
