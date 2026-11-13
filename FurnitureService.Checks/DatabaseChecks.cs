using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using FurnitureDatabase;

namespace FurnitureService.Checks
{
    /// <summary>
    /// Runs the real FilterAppSettingsSql statements against a throwaway LocalDB database
    /// (created and dropped here). Skipped, not failed, when LocalDB is not installed.
    /// </summary>
    internal static class DatabaseChecks
    {
        private const string Server = @"Server=(localdb)\MSSQLLocalDB;Integrated Security=true;Connect Timeout=30;";

        private const string CreateTable =
            "CREATE TABLE FilterAppSettingsBigCommerce (" +
            "SettingsId uniqueidentifier NOT NULL PRIMARY KEY, Name nvarchar(max) NULL, Domain nvarchar(max) NULL, ClientId nvarchar(100) NULL, " +
            "StoreId nvarchar(100) NULL, AccessToken nvarchar(max) NULL, WebDavUser nvarchar(max) NULL, WebDavToken nvarchar(max) NULL, " +
            "WebDavPath nvarchar(max) NULL, DontLoadProductsFromSubCats bit NOT NULL DEFAULT 0, DontAddCatsToFilter bit NOT NULL DEFAULT 0, " +
            "Logins nvarchar(max) NULL, FilterList nvarchar(max) NULL, UserId nvarchar(50) NULL, UserEmail nvarchar(200) NULL, " +
            "CurrentStatus nvarchar(max) NULL, LastSync datetime NULL)";

        public static void Run(Action<string, bool> check)
        {
            var dbName = "FilterAppChecks_" + Guid.NewGuid().ToString("N");
            try
            {
                Exec(Server, "CREATE DATABASE [" + dbName + "]");
            }
            catch (Exception e)
            {
                Console.WriteLine("SKIP database checks (LocalDB not available: " + e.Message.Split('\n')[0].Trim() + ")");
                return;
            }

            var cs = Server + "Initial Catalog=" + dbName + ";";
            try
            {
                Exec(cs, CreateTable);
                // a record that exists before the generator's columns are added: it must come out with LegacyFiles on
                Exec(cs, "INSERT INTO FilterAppSettingsBigCommerce (SettingsId, StoreId, AccessToken) VALUES (NEWID(), 'before-columns', 'tok-before')");
                Exec(cs, FilterAppSettingsSql.AddFeedColumns);
                FeedColumnChecks(cs, check);
                RunScenarios(cs, check);
            }
            finally
            {
                try
                {
                    SqlConnection.ClearAllPools();
                    Exec(Server, "ALTER DATABASE [" + dbName + "] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [" + dbName + "]");
                }
                catch (Exception e)
                {
                    Console.WriteLine("     cleanup failed, drop database " + dbName + " by hand: " + e.Message);
                }
            }
        }

        // ---- files-only-filters 1.2: SkipCategories, LegacyFiles, LastRunReport ----
        private static void FeedColumnChecks(string cs, Action<string, bool> check)
        {
            var repeated = true;
            try { Exec(cs, FilterAppSettingsSql.AddFeedColumns); } catch { repeated = false; }
            check("feed columns: the migration can be run again", repeated);

            var sqlFile = RepoPaths.Find("FilterAppSettingsFeedColumns.sql");
            if (sqlFile == null) Console.WriteLine("SKIP feed columns: FilterAppSettingsFeedColumns.sql not found");
            else
            {
                Func<string, string> body = text => string.Join("|", text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                    .Where(l => !l.TrimStart().StartsWith("--")).Select(l => l.Trim()));
                check("feed columns: the .sql file at the repository root is the migration the code carries",
                    body(System.IO.File.ReadAllText(sqlFile)) == body(FilterAppSettingsSql.AddFeedColumns));
            }

            Func<string, string, object> val = (store, column) => Scalar<object>(cs, "SELECT TOP 1 " + column + " FROM FilterAppSettingsBigCommerce WHERE StoreId = @s", P("s", store));
            check("feed columns: an existing record has the old-client files on and nothing else set",
                (bool)val("before-columns", "LegacyFiles") && val("before-columns", "SkipCategories") == null && val("before-columns", "LastRunReport") == null);

            Upsert(cs, "installed", "tok");
            check("feed columns: a store installed afterwards also starts with the old-client files on", (bool)val("installed", "LegacyFiles"));

            var id = Scalar<Guid>(cs, FilterAppSettingsSql.SelectByStoreId, P("StoreId", "installed"));
            Exec(cs, "UPDATE FilterAppSettingsBigCommerce SET Logins = 'a,b', FilterList = 'Color', DontAddCatsToFilter = 1, LastSync = '2026-11-01T10:00:00' WHERE SettingsId = @i", P("i", id));

            Exec(cs, FilterAppSettingsSql.UpdateFeedAdminSettings, P("SettingsId", id), P("SkipCategories", "/furniture/;/sale/"), P("LegacyFiles", false));
            check("feed columns: the administrator's switches are written and read back",
                (string)val("installed", "SkipCategories") == "/furniture/;/sale/" && !(bool)val("installed", "LegacyFiles")
                && Rows(cs, FilterAppSettingsSql.SelectAllOnePerStore).Contains("installed"));

            // a failed run: status and report are written, LastSync stays
            Exec(cs, FilterAppSettingsSql.UpdateFeedRun, P("SettingsId", id), P("CurrentStatus", "failed"), P("LastRunReport", "{\"ok\":false}"), P("SetLastSync", false), P("LastSync", new DateTime(2026, 11, 12, 3, 0, 0)));
            check("feed columns: a failed run writes the report and keeps the last successful time",
                (string)val("installed", "LastRunReport") == "{\"ok\":false}" && (string)val("installed", "CurrentStatus") == "failed"
                && (DateTime)val("installed", "LastSync") == new DateTime(2026, 11, 1, 10, 0, 0));
            Exec(cs, FilterAppSettingsSql.UpdateFeedRun, P("SettingsId", id), P("CurrentStatus", ""), P("LastRunReport", "{\"ok\":true}"), P("SetLastSync", true), P("LastSync", new DateTime(2026, 11, 12, 3, 0, 0)));
            check("feed columns: a full success moves the last successful time",
                (DateTime)val("installed", "LastSync") == new DateTime(2026, 11, 12, 3, 0, 0) && (string)val("installed", "LastRunReport") == "{\"ok\":true}");
            check("feed columns: the run's write leaves the merchant's columns and the administrator's switches alone",
                (string)val("installed", "Logins") == "a,b" && (string)val("installed", "FilterList") == "Color" && (bool)val("installed", "DontAddCatsToFilter")
                && (string)val("installed", "SkipCategories") == "/furniture/;/sale/" && !(bool)val("installed", "LegacyFiles"));
            Exec(cs, "DELETE FROM FilterAppSettingsBigCommerce WHERE StoreId IN ('installed', 'before-columns')");
        }

        private static void RunScenarios(string cs, Action<string, bool> check)
        {
            Func<string, int> count = store => Scalar<int>(cs, "SELECT COUNT(*) FROM FilterAppSettingsBigCommerce WHERE StoreId = @s", P("s", store));
            Func<string, string, string> col = (store, c) => Scalar<string>(cs, "SELECT TOP 1 " + c + " FROM FilterAppSettingsBigCommerce WHERE StoreId = @s " + FilterAppSettingsSql.PreferredRowOrder, P("s", store));

            // ---- first install, repeated callback, reinstall ----
            check("upsert: first install inserts", Upsert(cs, "s1", "tok-1", email: "a@x.com", userId: "7") == (int)FilterAppUpsertResult.Inserted && count("s1") == 1);
            check("upsert: repeated callback with the same token is Unchanged and adds no row",
                Upsert(cs, "s1", "tok-1", email: "a@x.com", userId: "7") == (int)FilterAppUpsertResult.Unchanged && count("s1") == 1);
            check("upsert: reinstall with a new token reports TokenChanged, keeps one row",
                Upsert(cs, "s1", "tok-2", email: "b@x.com", userId: "8") == (int)FilterAppUpsertResult.TokenChanged && count("s1") == 1);
            check("upsert: new token and installer are stored", col("s1", "AccessToken") == "tok-2" && col("s1", "UserEmail") == "b@x.com" && col("s1", "UserId") == "8");
            check("upsert: another store is a separate record", Upsert(cs, "s2", "tok-x") == (int)FilterAppUpsertResult.Inserted && count("s2") == 1 && count("s1") == 1);

            // ---- what an existing record keeps ----
            Upsert(cs, "keep", "t1", name: "Shop", domain: "shop.example.com", webDavPath: "dav://shop", webDavToken: "wt", webDavUser: "wu");
            Exec(cs, "UPDATE FilterAppSettingsBigCommerce SET DontAddCatsToFilter = 1, DontLoadProductsFromSubCats = 1, Logins = 'a,b', FilterList = 'Color', " +
                     "CurrentStatus = 'ok', LastSync = '2026-11-01T10:00:00' WHERE StoreId = 'keep'");
            Upsert(cs, "keep", "t2"); // Auth passes empty strings and false flags
            check("upsert: empty Name/Domain/WebDAV do not wipe existing values",
                col("keep", "Name") == "Shop" && col("keep", "Domain") == "shop.example.com"
                && col("keep", "WebDavPath") == "dav://shop" && col("keep", "WebDavToken") == "wt" && col("keep", "WebDavUser") == "wu");
            check("upsert: merchant columns survive a reinstall",
                Scalar<bool>(cs, "SELECT DontAddCatsToFilter FROM FilterAppSettingsBigCommerce WHERE StoreId='keep'")
                && Scalar<bool>(cs, "SELECT DontLoadProductsFromSubCats FROM FilterAppSettingsBigCommerce WHERE StoreId='keep'")
                && col("keep", "Logins") == "a,b" && col("keep", "FilterList") == "Color" && col("keep", "CurrentStatus") == "ok"
                && Scalar<DateTime>(cs, "SELECT LastSync FROM FilterAppSettingsBigCommerce WHERE StoreId='keep'") == new DateTime(2026, 11, 1, 10, 0, 0));
            Upsert(cs, "keep", "t3", name: "New name", domain: "new.example.com");
            check("upsert: non-empty Name and Domain replace the old ones", col("keep", "Name") == "New name" && col("keep", "Domain") == "new.example.com");

            // ---- simultaneous install callbacks (the double-callback bug) ----
            var results = new int[20];
            Parallel.For(0, results.Length, new ParallelOptions { MaxDegreeOfParallelism = 20 },
                i => results[i] = Upsert(cs, "race", "tok-race", email: "race@x.com"));
            check("upsert: 20 simultaneous callbacks leave exactly one record", count("race") == 1);
            check("upsert: exactly one of them inserted, the rest saw the record",
                results.Count(r => r == (int)FilterAppUpsertResult.Inserted) == 1
                && results.Count(r => r == (int)FilterAppUpsertResult.Unchanged) == results.Length - 1);

            // ---- legacy duplicates: deterministic read, one per store, upsert touches only the preferred row ----
            var older = Guid.NewGuid(); var newer = Guid.NewGuid(); var never = Guid.NewGuid();
            InsertRaw(cs, older, "dup", "tok-old", "2026-10-01T00:00:00");
            InsertRaw(cs, newer, "dup", "tok-new", "2026-10-20T00:00:00");
            InsertRaw(cs, never, "dup", "tok-never", null);
            check("read: most recent LastSync wins, never-synced rows sort last",
                Scalar<Guid>(cs, FilterAppSettingsSql.SelectByStoreId, P("StoreId", "dup")) == newer);
            check("read: result is stable between calls",
                Scalar<Guid>(cs, FilterAppSettingsSql.SelectByStoreId, P("StoreId", "dup")) == Scalar<Guid>(cs, FilterAppSettingsSql.SelectByStoreId, P("StoreId", "dup")));

            var all = Rows(cs, FilterAppSettingsSql.SelectAllOnePerStore);
            check("read all: one row per store (dup collapsed)", all.Count(r => r == "dup") == 1);
            check("read all: other stores still listed", new[] { "s1", "s2", "keep", "race" }.All(s => all.Contains(s)));
            check("read all: the dup row is the same one a single read returns",
                Scalar<Guid>(cs, "SELECT SettingsId FROM (" + FilterAppSettingsSql.SelectAllOnePerStore + ") x WHERE StoreId = 'dup'") == newer);

            Upsert(cs, "dup", "tok-fresh");
            check("upsert: with duplicates only the preferred row is updated",
                Scalar<string>(cs, "SELECT AccessToken FROM FilterAppSettingsBigCommerce WHERE SettingsId = @i", P("i", newer)) == "tok-fresh"
                && Scalar<string>(cs, "SELECT AccessToken FROM FilterAppSettingsBigCommerce WHERE SettingsId = @i", P("i", older)) == "tok-old"
                && Scalar<string>(cs, "SELECT AccessToken FROM FilterAppSettingsBigCommerce WHERE SettingsId = @i", P("i", never)) == "tok-never"
                && count("dup") == 3);

            // ---- rows with no StoreId must not collapse into one another or disappear ----
            InsertRaw(cs, Guid.NewGuid(), null, "n1", null);
            InsertRaw(cs, Guid.NewGuid(), null, "n2", null);
            check("read all: rows without StoreId are not merged",
                Scalar<int>(cs, "SELECT COUNT(*) FROM (" + FilterAppSettingsSql.SelectAllOnePerStore + ") x WHERE StoreId IS NULL") == 2);
        }

        private static int Upsert(string cs, string storeId, string token, string name = "", string domain = "", string webDavPath = "",
            string webDavToken = "", string webDavUser = "", string userId = "1", string email = "owner@example.com")
        {
            return Scalar<int>(cs, FilterAppSettingsSql.Upsert,
                P("SettingsId", Guid.NewGuid()), P("Name", name), P("Domain", domain), P("ClientId", "client"), P("StoreId", storeId),
                P("AccessToken", token), P("WebDavPath", webDavPath), P("WebDavToken", webDavToken), P("WebDavUser", webDavUser),
                P("UserId", userId), P("UserEmail", email), P("DontLoadProductsFromSubCats", false), P("DontAddCatsToFilter", false),
                P("Logins", ""), P("FilterList", ""));
        }

        private static void InsertRaw(string cs, Guid id, string storeId, string token, string lastSync)
        {
            Exec(cs, "INSERT INTO FilterAppSettingsBigCommerce (SettingsId, StoreId, AccessToken, LastSync) VALUES (@id, @s, @t, @l)",
                P("id", id), P("s", storeId), P("t", token), P("l", lastSync == null ? (object)DBNull.Value : DateTime.Parse(lastSync)));
        }

        private static List<string> Rows(string cs, string sql)
        {
            var list = new List<string>();
            using (var cn = new SqlConnection(cs))
            using (var cmd = new SqlCommand(sql, cn))
            {
                cn.Open();
                using (var r = cmd.ExecuteReader())
                {
                    var ordinal = r.GetOrdinal("StoreId");
                    while (r.Read()) list.Add(r.IsDBNull(ordinal) ? null : r.GetString(ordinal));
                }
            }
            return list;
        }

        private static KeyValuePair<string, object> P(string name, object value) { return new KeyValuePair<string, object>(name, value ?? DBNull.Value); }

        private static void Exec(string cs, string sql, params KeyValuePair<string, object>[] parameters)
        {
            using (var cn = new SqlConnection(cs))
            using (var cmd = Command(cn, sql, parameters))
            {
                cn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        private static T Scalar<T>(string cs, string sql, params KeyValuePair<string, object>[] parameters)
        {
            using (var cn = new SqlConnection(cs))
            using (var cmd = Command(cn, sql, parameters))
            {
                cn.Open();
                var value = cmd.ExecuteScalar();
                return value == null || value is DBNull ? default(T) : (T)value;
            }
        }

        private static SqlCommand Command(SqlConnection cn, string sql, KeyValuePair<string, object>[] parameters)
        {
            var cmd = new SqlCommand(sql, cn);
            foreach (var p in parameters) cmd.Parameters.AddWithValue("@" + p.Key, p.Value);
            return cmd;
        }
    }
}
