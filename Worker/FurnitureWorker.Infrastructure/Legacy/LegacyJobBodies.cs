using FurnitureService;
using FurnitureService.Filter;
using FurnitureWorker.Application.Boxes;
using FurnitureWorker.Application.Jobs;

namespace FurnitureWorker.Infrastructure.Legacy;

/// <summary>
/// The job bodies of FurnitureService/RunIt.cs, call for call, with three changes: every legacy Task is awaited (RunIt
/// dropped some with "_ =", so their errors were lost and the next job started early), the box cache reload inside
/// AllProcess is awaited instead of started in the background, and nothing restarts a timer here (JobScheduler does).
/// Mail subjects keep their legacy text.
/// </summary>
public sealed class LegacyJobBodies : IJobBodies
{
    private readonly Dictionary<string, Func<CancellationToken, Task>> bodies;

    public LegacyJobBodies(SkuBoxCache boxes)
    {
        ArgumentNullException.ThrowIfNull(boxes);
        bodies = new(StringComparer.Ordinal)
        {
            ["AllProcess"] = async ct =>
            {
                var n = new NotifyLog();
                try
                {
                    await new ImportProducts(n).FillAshleyProductsByPage(AllUpdate: false).ConfigureAwait(false);
                    await new ImportProducts(n).FillAshleyPackageApiByPage(saveonlypageinfo: true, false).ConfigureAwait(false);
                    new ImportProducts(n).FillComplexSkuAPIProducts();
                    new ImportProducts(n).FillDirectItemFullDataByApisSku();
                }
                catch (UnException)
                {
                    n.AddNotify(n.UnauthorizedAshleyApi, "Attention Unauthorized Error");
                }

                new ImportProducts(n).FillComplexSku();
                await boxes.ReloadAsync(ct).ConfigureAwait(false);
                await new ExportProducts(n).ExportShopifyCustomer().ConfigureAwait(false);
                await new ExportProducts(n).ExportToBigCommerceV3().ConfigureAwait(false);
                n.SendLog("FurnitureService.All Process. " + DateTime.Now.ToLongDateString());
                n.Reset();
            },
            ["ApiPage"] = async _ =>
            {
                var n = new NotifyLog();
                try
                {
                    await new ImportProducts(n).FillAshleyProductsByPage(true).ConfigureAwait(false);
                    await new ImportProducts(n).FillAshleyPackageApiByPage(saveonlypageinfo: true, true).ConfigureAwait(false);
                }
                catch (UnException)
                {
                    n.AddNotify(n.UnauthorizedAshleyApi, "Auth error");
                }

                await n.SendLogAsync("Search by list api. " + Now()).ConfigureAwait(false);
                n.Reset();
            },
            ["ApiDetails"] = async _ =>
            {
                var n = new NotifyLog();
                new ImportProducts(n).FillAshleyProductsByItem();
                await n.SendLogAsync("Fill search by API." + Now()).ConfigureAwait(false);
                n.Reset();
            },
            ["DirectByCustomer"] = async _ =>
            {
                var n = new NotifyLog();
                await new ExportProducts(n).ExportToBigCommerceV3Customer().ConfigureAwait(false);
                await n.SendLogAsync("Ashley Direct Search Report " + Now()).ConfigureAwait(false);
                n.Reset();
            },
            ["DirectDetails"] = async _ =>
            {
                var n = new NotifyLog();
                new ImportProducts(n).FillAshleyDirectUpdateProductsByItem();
                await n.SendLogAsync("Fill products by Direct. " + Now()).ConfigureAwait(false);
                n.Reset();
            },
            ["ExportBigCommerce"] = async _ =>
            {
                var n = new NotifyLog();
                await new ExportProducts(n).ExportToBigCommerceV3().ConfigureAwait(false);
                await n.SendLogAsync("taskExportBigCommerce " + Now()).ConfigureAwait(false);
                n.Reset();
            },
            ["FillFromAPIAndSaveAllCoasterProducts"] = async _ =>
            {
                var n = new NotifyLog();
                await new ImportProducts(n).CoasterAPIProductsFillToDatabase().ConfigureAwait(false);
                FurnitureService.Program.LogIt(FurnitureService.Program.LogType.Info, "CoasterAPIProductsFillToDatabase end work", "Coaster");
                await new ImportProducts(n).SaveAllCoasterProductsToProductImported(SSettings.AshleyCustomer).ConfigureAwait(false);
                n.Reset();
            },
            ["StartFilter"] = _ =>
            {
                FeedRun.Start();
                return Task.CompletedTask;
            },
            ["ExportBigCommerceNoImagesVariants"] = async _ =>
            {
                var n = new NotifyLog();
                await new ExportProducts(n).ExportToBigCommerceV3(false).ConfigureAwait(false);
                await n.SendLogAsync("taskExportBigCommerce " + Now()).ConfigureAwait(false);
                n.Reset();
            },
            // RunActionOnStart "ExportBigCommerceCustomer" ran the task without a mail (taskAshleyDirectCustomer).
            ["ExportBigCommerceCustomer"] = WithNotify(n => new ExportProducts(n).ExportToBigCommerceV3Customer()),
            ["ExportShopifyCustomer"] = WithNotify(n => new ExportProducts(n).ExportShopifyCustomer()),
            ["DeleteProdsShopifyCustomer"] = WithNotifySync(n => new ExportProducts(n).DeleteShopifyProducts()),
            ["DeleteShopifyProductsDoesnotExits"] = async _ =>
            {
                var n = new NotifyLog();
                await new ExportProducts(n).DeleteShopifyProductsDoesnotExits().ConfigureAwait(false);
                await n.SendLogAsync("taskDeleteShopifyProducts that does not exists " + Now()).ConfigureAwait(false);
                n.Reset();
            },
            ["DirectDetailsByApi"] = async _ =>
            {
                var n = new NotifyLog();
                new ImportProducts(n).FillDirectItemFullDataByApisSku();
                await n.SendLogAsync("taskDirectDetailsByApi " + Now()).ConfigureAwait(false);
                n.Reset();
            },
            ["ExportRemap"] = async _ =>
            {
                var n = new NotifyLog();
                await new ExportProducts(n).ExportRemapV3Customer().ConfigureAwait(false);
                await n.SendLogAsync("taskExportRemap " + Now()).ConfigureAwait(false);
                n.Reset();
            },

            // One-off commands.
            ["FillComplexSku"] = WithNotifySync(n =>
            {
                FurnitureService.Program.LogIt(FurnitureService.Program.LogType.Info, "Try FillComplexSku");
                new ImportProducts(n).FillComplexSku();
                FurnitureService.Program.LogIt(FurnitureService.Program.LogType.Info, "End FillComplexSku");
            }),
            ["OptionsSetDefault"] = WithNotifySync(n =>
            {
                FurnitureService.Program.LogIt(FurnitureService.Program.LogType.Info, "Try OptionsSetDefault");
                new ExportProducts(n).ExportUpdateOptionsSetDefault();
                FurnitureService.Program.LogIt(FurnitureService.Program.LogType.Info, "End OptionsSetDefault");
            }),
            ["AutomapCategories"] = WithNotifySync(n => new ImportProducts(n).AutoMapCustomCategory()),
            ["RenameProducts"] = WithNotify(n => new ExportProducts(n).ExportRenameProducts()),
            ["ProductUpdateChannel"] = WithNotifySync(n => new ExportProducts(n).ExportProductUpdateChannel()),
            ["DeleteFbt-Product"] = WithNotifySync(n => new ExportProducts(n).ExportToDeleteCustomFields("Fbt-Product")),
            ["DeleteVariants"] = WithNotifySync(n => new ExportProducts(n).ExportToDeleteVariantsV2()),
            ["DeleteWrongVariants"] = WithNotifySync(n => new ExportProducts(n).DeleteWrongVariants()),
            ["UpdateVariants"] = WithNotifySync(n => new ExportProducts(n).ExportToBigCommerceVariantsV3()),
            ["SyncCategory"] = WithNotifySync(n => _ = new ExportProducts(n).SyncCategoryBigCommerce()),
            ["DeleteCoasterProducts"] = WithNotify(n => new ExportProducts(n).ExportToDeleteCoasterProducts()),
            ["DeleteProducts"] = WithNotify(n => new ExportProducts(n).ExportToDeleteProductsV2()),
            ["FillPackageApiByPage"] = WithNotify(n => new ImportProducts(n).FillAshleyPackageApiByPage(saveonlypageinfo: false, true)),
            ["DeleteDiscontinued"] = WithNotifySync(n => new ExportProducts(n).DeleteDiscontinuedProducts()),
            ["ExportDescriptionFixProducts"] = WithNotify(n => new ExportProducts(n).ExportDescriptionFixProducts()),
            ["ExportAuditImages"] = WithNotify(n => new ExportProducts(n).ExportAuditImages(true)),
            ["ExportSetThumbImages"] = WithNotify(n => new ExportProducts(n).ExportSetThumbImages()),
            ["ExportSetProductSize"] = WithNotify(n => new ExportProducts(n).ExportSetProductSize()),
            ["ExportAuditImagesDelete"] = WithNotify(n => new ExportProducts(n).ExportAuditImages(false)),
            ["ExportAuditProducts"] = WithNotify(n => new ExportProducts(n).ExportAuditProducts()),
            ["ExportAuditProductsDelete"] = WithNotify(n => new ExportProducts(n).ExportAuditProducts(false)),
            ["AuditDBviaAPI"] = WithNotify(n => new ImportProducts(n).AuditDBviaAPI()),
        };
    }

    public IReadOnlyCollection<string> Names => bodies.Keys;

    public Func<CancellationToken, Task> BodyOf(string name) =>
        bodies.TryGetValue(name, out var body) ? body : throw new KeyNotFoundException("No job named " + name);

    // The legacy subjects appended DateTime.Now with the server's culture.
    private static string Now() => DateTime.Now.ToString(System.Globalization.CultureInfo.CurrentCulture);

    private static Func<CancellationToken, Task> WithNotify(Func<NotifyLog, Task> body) => async _ =>
    {
        var n = new NotifyLog();
        await body(n).ConfigureAwait(false);
        n.Reset();
    };

    private static Func<CancellationToken, Task> WithNotifySync(Action<NotifyLog> body) => _ =>
    {
        var n = new NotifyLog();
        body(n);
        n.Reset();
        return Task.CompletedTask;
    };
}
