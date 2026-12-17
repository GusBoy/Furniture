namespace FurnitureWorker.Application.Jobs;

/// <summary>
/// Every job the legacy RunIt.Start could run, with the timer each one had. Read from FurnitureService/RunIt.cs:
/// the eight jobs started in the normal mode, the seven more that RunActionOnStart could start (some of them then kept
/// running on a timer), and the twenty-two one-off commands. Not ported, because RunIt never started them:
/// AllProcessDirect (AllProcessDirectImportAndExport), the out-of-stock mail (AshleyNewProductToday), the second
/// ExportBigCommerceCustomer task that also mailed a report, and the long-period ExportAuditProductsDelete timer.
/// </summary>
public static class JobCatalog
{
    private static readonly JobDefinition[] Jobs =
    [
        // Started in the normal mode (RunActionOnStart empty).
        new("AllProcess", "AllProcessImportAndExport", LongPeriod: false, Repeats: true, Scheduled: true),
        new("ApiPage", "AshleyUpdateByPageTime", LongPeriod: false, Repeats: true, Scheduled: true),
        new("ApiDetails", "AshleyUpdateByItemTime", LongPeriod: false, Repeats: true, Scheduled: true),
        // These two never restarted their timer: one run per service start (Q-15).
        new("DirectByCustomer", "AshleyDirectUpdateByPageTime", LongPeriod: false, Repeats: false, Scheduled: true),
        new("DirectDetails", "AshleyDirectUpdateByItemTime", LongPeriod: false, Repeats: false, Scheduled: true),
        new("ExportBigCommerce", "ExportBigCommerceTime", LongPeriod: false, Repeats: true, Scheduled: true),
        new("FillFromAPIAndSaveAllCoasterProducts", "CoasterLoadFromAPI", LongPeriod: false, Repeats: true, Scheduled: true),
        new("StartFilter", "Orange5FilterAPI", LongPeriod: false, Repeats: true, Scheduled: true),

        // Only through RunActionOnStart; the ones that restarted their timer then go on daily.
        new("ExportBigCommerceNoImagesVariants", "ExportBigCommerceTime", LongPeriod: false, Repeats: true, Scheduled: false),
        new("ExportBigCommerceCustomer", null, LongPeriod: false, Repeats: false, Scheduled: false),
        new("ExportShopifyCustomer", "ExportShopifyTime", LongPeriod: false, Repeats: false, Scheduled: false),
        new("DeleteProdsShopifyCustomer", null, LongPeriod: false, Repeats: false, Scheduled: false),
        new("DeleteShopifyProductsDoesnotExits", "ExportAuditProductsDelete", LongPeriod: true, Repeats: true, Scheduled: false),
        new("DirectDetailsByApi", "AshleyUpdateByPageTime", LongPeriod: false, Repeats: true, Scheduled: false),
        new("ExportRemap", "ExportBigCommerceTime", LongPeriod: false, Repeats: true, Scheduled: false),

        // One-off commands of RunActionOnStart.
        OneOff("FillComplexSku"),
        OneOff("OptionsSetDefault"),
        OneOff("AutomapCategories"),
        OneOff("RenameProducts"),
        OneOff("ProductUpdateChannel"),
        OneOff("DeleteFbt-Product"),
        OneOff("DeleteVariants"),
        OneOff("DeleteWrongVariants"),
        OneOff("UpdateVariants"),
        OneOff("SyncCategory"),
        OneOff("DeleteCoasterProducts"),
        OneOff("DeleteProducts"),
        OneOff("FillPackageApiByPage"),
        OneOff("DeleteDiscontinued"),
        OneOff("ExportDescriptionFixProducts"),
        OneOff("ExportAuditImages"),
        OneOff("ExportSetThumbImages"),
        OneOff("ExportSetProductSize"),
        OneOff("ExportAuditImagesDelete"),
        OneOff("ExportAuditProducts"),
        OneOff("ExportAuditProductsDelete"),
        OneOff("AuditDBviaAPI"),
    ];

    public static IReadOnlyList<JobDefinition> All => Jobs;

    /// <summary>The time settings the jobs read (Worker:Schedule:{key}).</summary>
    public static IReadOnlyList<string> TimeKeys { get; } =
        Jobs.Select(j => j.TimeKey).OfType<string>().Distinct(StringComparer.Ordinal).ToArray();

    /// <summary>The job with this exact name (case-sensitive, like the legacy switch), or null.</summary>
    public static JobDefinition? Find(string name) =>
        Array.Find(Jobs, j => string.Equals(j.Name, name, StringComparison.Ordinal));

    private static JobDefinition OneOff(string name) => new(name, null, LongPeriod: false, Repeats: false, Scheduled: false);
}
