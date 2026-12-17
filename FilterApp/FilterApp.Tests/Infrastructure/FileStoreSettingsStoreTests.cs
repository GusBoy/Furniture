using FilterApp.Application.Stores;
using FilterApp.Infrastructure.Options;
using FilterApp.Infrastructure.Storage;
using FurnitureCommon.Filters;
using Newtonsoft.Json;

namespace FilterApp.Tests.Infrastructure;

public sealed class FileStoreSettingsStoreTests : IDisposable
{
    private readonly string root = Directory.CreateTempSubdirectory("filterapp-tests-").FullName;
    private readonly StoreHash store = StoreHash.Parse("abc123");

    private FileStoreSettingsStore Store() => new(Microsoft.Extensions.Options.Options.Create(new StorageOptions { SettingsRoot = root }));

    public void Dispose() => Directory.Delete(root, recursive: true);

    [Fact]
    public void The_file_is_settings_json_in_the_stores_folder_as_before() =>
        Assert.Equal(Path.Combine(root, "abc123", "settings.json"), Store().PathFor(store));

    [Fact]
    public async Task A_store_without_a_file_has_no_settings() =>
        Assert.Null(await Store().ReadAsync(store, TestContext.Current.CancellationToken));

    [Fact]
    public async Task Written_settings_read_back_and_stay_readable_by_the_legacy_code()
    {
        var settings = FilterSettings.ForNewStore("abc123");
        settings.On = true;
        settings.SearchSynonyms = "sofa, couch";

        await Store().WriteAsync(store, settings, TestContext.Current.CancellationToken);

        var back = await Store().ReadAsync(store, TestContext.Current.CancellationToken);
        Assert.True(back!.On);
        Assert.Equal("sofa, couch", back.SearchSynonyms);

        // The generator and FilterAppWeb read it with plain Newtonsoft.Json.
        var legacy = JsonConvert.DeserializeObject<FilterSettings>(await File.ReadAllTextAsync(Store().PathFor(store), TestContext.Current.CancellationToken));
        Assert.Equal(5, legacy!.RangesViewModels.Count);
        Assert.Equal(["settings.json"], Directory.GetFiles(Path.Combine(root, "abc123")).Select(Path.GetFileName));
    }

    [Fact]
    public async Task Defaults_are_written_once()
    {
        Assert.True(await Store().CreateDefaultsIfMissingAsync(store, TestContext.Current.CancellationToken));

        var settings = (await Store().ReadAsync(store, TestContext.Current.CancellationToken))!;
        settings.On = true;
        await Store().WriteAsync(store, settings, TestContext.Current.CancellationToken);

        Assert.False(await Store().CreateDefaultsIfMissingAsync(store, TestContext.Current.CancellationToken));
        Assert.True((await Store().ReadAsync(store, TestContext.Current.CancellationToken))!.On);
    }
}
