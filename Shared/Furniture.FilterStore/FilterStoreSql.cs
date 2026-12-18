namespace Furniture.FilterStore;

/// <summary>
/// SQL for <c>filters.store</c>, the PostgreSQL version of FurnitureDatabase.FilterAppSettingsSql. Same rules: the run writes only its
/// columns, an install refreshes only the token and the installer, and empty values never replace stored ones.
/// </summary>
internal static class FilterStoreSql
{
    public const string Columns =
        "settings_id, name, domain, client_id, store_id, access_token, web_dav_user, web_dav_token, web_dav_path, " +
        "dont_load_products_from_sub_cats, dont_add_cats_to_filter, logins, filter_list, user_id, user_email, current_status, " +
        "last_sync, skip_categories, legacy_files, last_run_report";

    /// <summary>One record per store (store_id is unique). Records without a store come too, as in SQL Server.</summary>
    public const string SelectAll =
        "SELECT " + Columns + " FROM filters.store ORDER BY last_sync DESC NULLS LAST, settings_id";

    public const string SelectByStoreId = "SELECT " + Columns + " FROM filters.store WHERE store_id = @store_id";

    public const string UpdateFeedRun =
        "UPDATE filters.store SET current_status = @current_status, last_run_report = @last_run_report, " +
        "last_sync = CASE WHEN @set_last_sync THEN @last_sync ELSE last_sync END WHERE settings_id = @settings_id";

    /// <summary>Serialises installs of one store for the rest of the transaction (two install callbacks at once).</summary>
    public const string LockStore = "SELECT pg_advisory_xact_lock(hashtextextended('filters.store:' || @store_id, 0))";

    public const string FindForInstall = "SELECT settings_id, access_token FROM filters.store WHERE store_id = @store_id FOR UPDATE";

    public const string Insert =
        "INSERT INTO filters.store (settings_id, name, domain, client_id, store_id, access_token, web_dav_path, web_dav_token, " +
        "web_dav_user, user_id, user_email, dont_load_products_from_sub_cats, dont_add_cats_to_filter, logins, filter_list) " +
        "VALUES (@settings_id, @name, @domain, @client_id, @store_id, @access_token, @web_dav_path, @web_dav_token, " +
        "@web_dav_user, @user_id, @user_email, @dont_load_products_from_sub_cats, @dont_add_cats_to_filter, @logins, @filter_list)";

    public const string RefreshInstall =
        "UPDATE filters.store SET client_id = @client_id, access_token = @access_token, user_id = @user_id, user_email = @user_email, " +
        "name = COALESCE(NULLIF(@name, ''), name), domain = COALESCE(NULLIF(@domain, ''), domain), " +
        "web_dav_path = COALESCE(NULLIF(@web_dav_path, ''), web_dav_path), " +
        "web_dav_token = COALESCE(NULLIF(@web_dav_token, ''), web_dav_token), " +
        "web_dav_user = COALESCE(NULLIF(@web_dav_user, ''), web_dav_user) WHERE settings_id = @settings_id";

    public const string DeleteByStoreId = "DELETE FROM filters.store WHERE store_id = @store_id";
}
