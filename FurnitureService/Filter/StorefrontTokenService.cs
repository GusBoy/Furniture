using System;
using System.IO;
using BigCommerceAPI;
using BigCommerceAPI.Data;
using FurnitureCommon.Filters;
using Newtonsoft.Json;

namespace FurnitureService.Filter
{
    public enum StorefrontTokenOutcome
    {
        /// <summary>Token is still valid, nothing was done.</summary>
        Unchanged,
        /// <summary>A new token was issued and published.</summary>
        Issued,
        /// <summary>The app has no Storefront API Tokens scope (HTTP 403).</summary>
        MissingScope,
        /// <summary>No local settings.json to merge into yet.</summary>
        Skipped,
        /// <summary>Any other failure; settings.json was left as it was.</summary>
        Failed
    }

    /// <summary>
    /// Issues and rotates the Storefront GraphQL token of a store and publishes it in settings.json.
    /// Never throws: one store failing must not stop the daily run for the others.
    /// </summary>
    public class StorefrontTokenService
    {
        private readonly Action<string> log;
        private readonly Func<DateTimeOffset> clock;
        private readonly TokenLifetime lifetime;

        public StorefrontTokenService(Action<string> log = null, Func<DateTimeOffset> clock = null, TokenLifetime lifetime = null)
        {
            this.log = log ?? (_ => { });
            this.clock = clock ?? (() => DateTimeOffset.UtcNow);
            this.lifetime = lifetime ?? TokenLifetime.Daily;
        }

        /// <summary>Issues a token into <paramref name="settings"/> when it is missing or about to expire.</summary>
        public StorefrontTokenOutcome EnsureToken(IStorefrontTokenApi api, FilterSettings settings, string storeId)
        {
            var now = clock();
            if (!lifetime.NeedsRotation(settings.StorefrontToken, settings.TokenExpires, now))
            {
                return StorefrontTokenOutcome.Unchanged;
            }

            try
            {
                var store = api.StoreGet();
                var channelId = settings.ChannelId ?? 1;
                var expires = lifetime.NewExpiry(now);

                var request = new StorefrontTokenRequest { channel_id = channelId, expires_at = expires };
                request.allowed_cors_origins.AddRange(StorefrontTokenPolicy.AllowedOrigins(store, storeId));

                var token = api.StorefrontTokenCreate(request);

                settings.StorefrontToken = token;
                settings.TokenExpires = expires;
                settings.ChannelId = channelId;
                return StorefrontTokenOutcome.Issued;
            }
            catch (BcApiException e) when (e.Status == System.Net.HttpStatusCode.Forbidden)
            {
                log("Store " + storeId + ": cannot issue Storefront token, the app has no 'Storefront API Tokens' scope (HTTP 403). " +
                    "Add the scope in the BigCommerce Developer Portal and reinstall the app on this store.");
                return StorefrontTokenOutcome.MissingScope;
            }
            catch (Exception e)
            {
                log("Store " + storeId + ": issuing Storefront token failed: " + e.Message);
                return StorefrontTokenOutcome.Failed;
            }
        }

        /// <summary>
        /// Issues the token into the local settings.json when it is missing or about to expire; no WebDAV.
        /// The file is replaced only after the new content is fully written, so a failure leaves it as it was.
        /// </summary>
        public StorefrontTokenOutcome EnsureTokenInFile(IStorefrontTokenApi api, string storeId, string localSettingsPath)
        {
            string tempPath = localSettingsPath + ".new";
            try
            {
                if (!File.Exists(localSettingsPath))
                {
                    log("Store " + storeId + ": no local settings.json yet, token not issued.");
                    return StorefrontTokenOutcome.Skipped;
                }

                var settings = JsonConvert.DeserializeObject<FilterSettings>(File.ReadAllText(localSettingsPath));
                if (settings == null)
                {
                    log("Store " + storeId + ": local settings.json is empty or invalid, token not issued.");
                    return StorefrontTokenOutcome.Failed;
                }

                var outcome = EnsureToken(api, settings, storeId);
                if (outcome != StorefrontTokenOutcome.Issued)
                {
                    return outcome;
                }

                File.WriteAllText(tempPath, JsonConvert.SerializeObject(settings));
                File.Copy(tempPath, localSettingsPath, true);

                log("Store " + storeId + ": Storefront token issued, expires " +
                    DateTimeOffset.FromUnixTimeSeconds(settings.TokenExpires.Value).ToString("yyyy-MM-dd") + ".");
                return StorefrontTokenOutcome.Issued;
            }
            catch (Exception e)
            {
                log("Store " + storeId + ": issuing Storefront token failed: " + e.Message);
                return StorefrontTokenOutcome.Failed;
            }
            finally
            {
                try { if (File.Exists(tempPath)) File.Delete(tempPath); } catch { }
            }
        }

        /// <summary>
        /// Reads the local settings.json, rotates the token if needed and publishes the result to WebDAV.
        /// The local file is replaced only after a successful upload, so a failed upload is retried next run.
        /// </summary>
        public StorefrontTokenOutcome PublishToken(
            IStorefrontTokenApi api,
            string storeId,
            string localSettingsPath,
            string webDavSettingsUrl,
            string webDavUser,
            string webDavToken,
            Action<string, string, string, string> upload)
        {
            string tempPath = localSettingsPath + ".new";
            try
            {
                if (!File.Exists(localSettingsPath))
                {
                    log("Store " + storeId + ": no local settings.json yet, token will be added after the first install.");
                    return StorefrontTokenOutcome.Skipped;
                }

                var settings = JsonConvert.DeserializeObject<FilterSettings>(File.ReadAllText(localSettingsPath));
                if (settings == null)
                {
                    log("Store " + storeId + ": local settings.json is empty or invalid, token not issued.");
                    return StorefrontTokenOutcome.Failed;
                }

                var outcome = EnsureToken(api, settings, storeId);
                if (outcome != StorefrontTokenOutcome.Issued)
                {
                    return outcome;
                }

                File.WriteAllText(tempPath, JsonConvert.SerializeObject(settings));
                upload(webDavSettingsUrl, tempPath, webDavUser, webDavToken);
                File.Copy(tempPath, localSettingsPath, true);

                log("Store " + storeId + ": Storefront token issued, expires " +
                    DateTimeOffset.FromUnixTimeSeconds(settings.TokenExpires.Value).ToString("yyyy-MM-dd") + ".");
                return StorefrontTokenOutcome.Issued;
            }
            catch (Exception e)
            {
                log("Store " + storeId + ": publishing Storefront token failed: " + e.Message);
                return StorefrontTokenOutcome.Failed;
            }
            finally
            {
                try { if (File.Exists(tempPath)) File.Delete(tempPath); } catch { }
            }
        }
    }
}
