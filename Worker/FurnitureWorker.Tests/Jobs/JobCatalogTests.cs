using System.Text.RegularExpressions;
using FurnitureWorker.Application.Boxes;
using FurnitureWorker.Application.Jobs;
using FurnitureWorker.Infrastructure.Legacy;
using FurnitureWorker.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace FurnitureWorker.Tests.Jobs;

public sealed partial class JobCatalogTests
{
    private static readonly string[] NormalModeJobs =
    [
        "AllProcess", "ApiPage", "ApiDetails", "DirectByCustomer", "DirectDetails", "ExportBigCommerce",
        "FillFromAPIAndSaveAllCoasterProducts", "StartFilter",
    ];

    [Fact]
    public void Names_are_unique() =>
        Assert.Equal(JobCatalog.All.Count, JobCatalog.All.Select(j => j.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count());

    [Fact]
    public void The_normal_mode_starts_the_eight_jobs_RunIt_started() =>
        Assert.Equal(NormalModeJobs, JobCatalog.All.Where(j => j.Scheduled).Select(j => j.Name));

    [Fact]
    public void Every_RunActionOnStart_case_of_RunIt_is_a_job_and_nothing_else()
    {
        // Characterization against the legacy source itself: the names of the switch in RunIt.Start.
        var source = File.ReadAllText(Path.Combine(Repo.Root, "FurnitureService", "RunIt.cs"));
        var legacy = CaseLabel().Matches(source).Select(m => m.Groups[1].Value).ToHashSet(StringComparer.Ordinal);

        Assert.Equal(legacy.Order(StringComparer.Ordinal), JobCatalog.All.Select(j => j.Name).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void The_time_keys_are_the_legacy_appSettings_keys() =>
        Assert.Equal(
            [
                "AllProcessImportAndExport", "AshleyDirectUpdateByItemTime", "AshleyDirectUpdateByPageTime", "AshleyUpdateByItemTime",
                "AshleyUpdateByPageTime", "CoasterLoadFromAPI", "ExportAuditProductsDelete", "ExportBigCommerceTime", "ExportShopifyTime",
                "Orange5FilterAPI",
            ],
            JobCatalog.TimeKeys.Order(StringComparer.Ordinal));

    [Fact]
    public void Only_the_audit_delete_job_uses_a_long_period() =>
        Assert.Equal(["DeleteShopifyProductsDoesnotExits"], JobCatalog.All.Where(j => j.LongPeriod).Select(j => j.Name));

    [Fact]
    public void Find_is_case_sensitive_like_the_legacy_switch()
    {
        Assert.NotNull(JobCatalog.Find("AllProcess"));
        Assert.Null(JobCatalog.Find("allprocess"));
        Assert.Null(JobCatalog.Find("Nope"));
    }

    [Fact]
    public void The_legacy_bodies_cover_exactly_the_catalog()
    {
        var bodies = new LegacyJobBodies(new SkuBoxCache(new InMemorySkuBoxSource(), NullLogger<SkuBoxCache>.Instance));

        Assert.Equal(JobCatalog.All.Select(j => j.Name).Order(StringComparer.Ordinal), bodies.Names.Order(StringComparer.Ordinal));
        Assert.Throws<KeyNotFoundException>(() => bodies.BodyOf("Nope"));
    }

    [GeneratedRegex(@"case\s+""([^""]+)""\s*:")]
    private static partial Regex CaseLabel();
}

/// <summary>The repository root (the folder with FurnitureService/), found from the test binaries.</summary>
public static class Repo
{
    public static string Root { get; } = Find();

    private static string Find()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "FurnitureService")) && Directory.Exists(Path.Combine(dir.FullName, "Worker")))
            {
                return dir.FullName;
            }
        }

        throw new DirectoryNotFoundException("Repository root not found above " + AppContext.BaseDirectory);
    }
}
