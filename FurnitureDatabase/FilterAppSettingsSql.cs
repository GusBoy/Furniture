namespace FurnitureDatabase
{
    /// <summary>What <c>AddFilterAppSettings</c> did with the store record.</summary>
    public enum FilterAppUpsertResult
    {
        /// <summary>No record existed for the store; one was created.</summary>
        Inserted = 0,
        /// <summary>The record existed and its access token changed (reinstall or re-authorisation).</summary>
        TokenChanged = 1,
        /// <summary>The record existed with the same access token (repeated install callback).</summary>
        Unchanged = 2
    }

    /// <summary>
    /// SQL for the FilterAppSettingsBigCommerce table. Plain strings with no dependencies, so the checks
    /// in FurnitureService.Checks run the exact same text against a throwaway LocalDB database.
    /// </summary>
    public static class FilterAppSettingsSql
    {
        /// <summary>
        /// Which row wins when a store has several (legacy duplicates, cleaned up by a separate tool):
        /// the most recently synchronised one; rows never synchronised (NULL) sort last; SettingsId breaks ties.
        /// </summary>
        public const string PreferredRowOrder = "ORDER BY LastSync DESC, SettingsId";

        public const string SelectByStoreId =
            "SELECT TOP 1 * FROM FilterAppSettingsBigCommerce WHERE StoreId = @StoreId " + PreferredRowOrder;

        /// <summary>One row per store, the same row <see cref="SelectByStoreId"/> returns.</summary>
        public const string SelectAllOnePerStore =
            "SELECT SettingsId, Name, Domain, ClientId, StoreId, AccessToken, WebDavUser, WebDavToken, WebDavPath, " +
            "DontLoadProductsFromSubCats, DontAddCatsToFilter, Logins, FilterList, UserId, UserEmail, CurrentStatus, LastSync, " +
            "SkipCategories, LegacyFiles, LastRunReport " +
            "FROM (SELECT *, ROW_NUMBER() OVER (PARTITION BY ISNULL(StoreId, CONVERT(varchar(36), SettingsId)) " +
            PreferredRowOrder + ") AS RowRank FROM FilterAppSettingsBigCommerce) AS ranked WHERE RowRank = 1";

        /// <summary>
        /// Run once on the database before the generator that reads these columns is deployed (repeatable: a column that exists is left alone).
        /// Existing records get <c>LegacyFiles</c> = 1 (they still run the old client), the other two stay empty. The same text is in
        /// FilterAppSettingsFeedColumns.sql at the repository root.
        /// </summary>
        public const string AddFeedColumns =
            "IF COL_LENGTH('FilterAppSettingsBigCommerce', 'SkipCategories') IS NULL\r\n" +
            "  ALTER TABLE FilterAppSettingsBigCommerce ADD SkipCategories nvarchar(max) NULL;\r\n" +
            "IF COL_LENGTH('FilterAppSettingsBigCommerce', 'LegacyFiles') IS NULL\r\n" +
            "  ALTER TABLE FilterAppSettingsBigCommerce ADD LegacyFiles bit NOT NULL CONSTRAINT DF_FilterAppSettingsBigCommerce_LegacyFiles DEFAULT 1;\r\n" +
            "IF COL_LENGTH('FilterAppSettingsBigCommerce', 'LastRunReport') IS NULL\r\n" +
            "  ALTER TABLE FilterAppSettingsBigCommerce ADD LastRunReport nvarchar(max) NULL;";

        /// <summary>
        /// The generator's result for one store record. Writes only these columns, so a merchant's save made during a run
        /// cannot be overwritten, and the run cannot overwrite it. <c>LastSync</c> changes only when <c>@SetLastSync</c> = 1 (full success).
        /// </summary>
        public const string UpdateFeedRun =
            "UPDATE FilterAppSettingsBigCommerce SET CurrentStatus = @CurrentStatus, LastRunReport = @LastRunReport, " +
            "LastSync = CASE WHEN @SetLastSync = 1 THEN @LastSync ELSE LastSync END WHERE SettingsId = @SettingsId";

        /// <summary>The administrator's switches; the merchant form never writes them.</summary>
        public const string UpdateFeedAdminSettings =
            "UPDATE FilterAppSettingsBigCommerce SET SkipCategories = @SkipCategories, LegacyFiles = @LegacyFiles WHERE SettingsId = @SettingsId";

        /// <summary>
        /// Insert-or-update by StoreId in one locked transaction, so two simultaneous install callbacks
        /// cannot both insert. Returns a <see cref="FilterAppUpsertResult"/> as an int.
        /// On an existing record only the token and the identity of the installer are refreshed;
        /// Name, Domain and WebDAV values are replaced only by non-empty new values, and the merchant's
        /// own columns (flags, Logins, FilterList, LastSync, CurrentStatus) are never touched.
        /// </summary>
        public const string Upsert =
            "SET XACT_ABORT ON;\r\n" +
            "BEGIN TRAN;\r\n" +
            "DECLARE @ExistingId uniqueidentifier, @SameToken bit;\r\n" +
            "SELECT TOP 1 @ExistingId = SettingsId, @SameToken = CASE WHEN AccessToken = @AccessToken THEN 1 ELSE 0 END\r\n" +
            "  FROM FilterAppSettingsBigCommerce WITH (UPDLOCK, HOLDLOCK)\r\n" +
            "  WHERE StoreId = @StoreId " + PreferredRowOrder + ";\r\n" +
            "IF @ExistingId IS NULL\r\n" +
            "BEGIN\r\n" +
            "  INSERT INTO FilterAppSettingsBigCommerce (SettingsId, Name, Domain, ClientId, StoreId, AccessToken, WebDavPath, WebDavToken,\r\n" +
            "    WebDavUser, UserId, UserEmail, DontLoadProductsFromSubCats, DontAddCatsToFilter, Logins, FilterList)\r\n" +
            "  VALUES (@SettingsId, @Name, @Domain, @ClientId, @StoreId, @AccessToken, @WebDavPath, @WebDavToken,\r\n" +
            "    @WebDavUser, @UserId, @UserEmail, @DontLoadProductsFromSubCats, @DontAddCatsToFilter, @Logins, @FilterList);\r\n" +
            "  COMMIT;\r\n" +
            "  SELECT 0;\r\n" +
            "END\r\n" +
            "ELSE\r\n" +
            "BEGIN\r\n" +
            "  UPDATE FilterAppSettingsBigCommerce SET\r\n" +
            "    ClientId = @ClientId, AccessToken = @AccessToken, UserId = @UserId, UserEmail = @UserEmail,\r\n" +
            "    Name = COALESCE(NULLIF(@Name, ''), Name),\r\n" +
            "    Domain = COALESCE(NULLIF(@Domain, ''), Domain),\r\n" +
            "    WebDavPath = COALESCE(NULLIF(@WebDavPath, ''), WebDavPath),\r\n" +
            "    WebDavToken = COALESCE(NULLIF(@WebDavToken, ''), WebDavToken),\r\n" +
            "    WebDavUser = COALESCE(NULLIF(@WebDavUser, ''), WebDavUser)\r\n" +
            "  WHERE SettingsId = @ExistingId;\r\n" +
            "  COMMIT;\r\n" +
            "  SELECT CASE WHEN @SameToken = 1 THEN 2 ELSE 1 END;\r\n" +
            "END";
    }
}
