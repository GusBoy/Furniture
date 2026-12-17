using FilterApp.Application.Install;
using FilterApp.Application.Settings;
using FilterApp.Application.Stores;
using FilterApp.Application.Uninstall;
using FilterApp.Tests.Fakes;
using FurnitureCommon.Filters;
using Microsoft.Extensions.Logging.Abstractions;

namespace FilterApp.Tests.Application;

/// <summary>The use cases wired to in-memory fakes.</summary>
public sealed class HandlerFixture
{
    public const string Store = "abc123";

    public InMemoryStoreRepository Stores { get; } = new();

    public InMemorySettingsStore Settings { get; } = new();

    public RecordingStorefrontSetup Storefront { get; } = new();

    public FakeOAuthClient OAuth { get; } = new();

    public FakeNotifier Notifier { get; } = new();

    public RecordingAdminEvents Admin { get; } = new();

    public ManualTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 12, 17, 10, 0, 0, TimeSpan.Zero));

    public StoreHash Hash { get; } = StoreHash.Parse(Store);

    public InstallApp Install() => new(OAuth, Stores, Settings, Storefront, Notifier,
        new InstallNotificationService(Clock), NullLogger<InstallApp>.Instance, Admin);

    public OpenSettings Open() => new(Stores, Settings, Storefront, Admin);

    public SaveSettings Save() => new(Stores, Settings, Storefront, NullLogger<SaveSettings>.Instance, Admin);

    public ApplyModeRequest ApplyMode() => new(Stores, Settings, Storefront, Admin, NullLogger<ApplyModeRequest>.Instance);

    public UninstallApp Uninstall() => new(Stores, Storefront, NullLogger<UninstallApp>.Instance, Admin);

    public void Installed(string token = "token-1") =>
        Stores.Add(new StoreRecord(Hash, FakeOAuthClient.ClientId, token, "42", "owner@example.com"));

    /// <summary>A settings file with two facets (Color ticked, Size not) and the default ranges and sorting choices.</summary>
    public FilterSettings WithSettings()
    {
        var settings = FilterSettings.ForNewStore(Store);
        settings.FiltersViewModels =
        [
            new CheckBoxViewModel { Id = 1, Text = "Color", IsChecked = true },
            new CheckBoxViewModel { Id = 2, Text = "Size", IsChecked = false },
        ];
        Settings.Put(Store, settings);
        return settings;
    }
}
