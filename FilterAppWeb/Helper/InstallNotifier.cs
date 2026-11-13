using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FurnitureDatabase;

namespace FilterAppWeb.Helper
{
    public enum InstallNotifyOutcome
    {
        /// <summary>The notification was sent.</summary>
        Sent,
        /// <summary>The store record already had this token: a repeated install callback.</summary>
        SkippedSameToken,
        /// <summary>A notification for this store went out less than the window ago.</summary>
        SkippedRecent,
        /// <summary>Sending failed; the install itself is not affected and a retry may send.</summary>
        Failed
    }

    /// <summary>
    /// One "app installed" email per install. The install callback can arrive several times for one
    /// installation, so a notification goes out only when the store record is new or its token changed,
    /// and never twice for the same store within <see cref="Window"/>. A failed send never breaks the install.
    /// </summary>
    public class InstallNotifier
    {
        public static readonly TimeSpan DefaultWindow = TimeSpan.FromMinutes(10);

        private readonly Func<DateTimeOffset> clock;
        private readonly Action<string> log;
        private readonly Dictionary<string, DateTimeOffset> lastSent = new Dictionary<string, DateTimeOffset>(StringComparer.OrdinalIgnoreCase);
        private readonly object sync = new object();

        public TimeSpan Window { get; private set; }

        public InstallNotifier(Func<DateTimeOffset> clock = null, TimeSpan? window = null, Action<string> log = null)
        {
            this.clock = clock ?? (() => DateTimeOffset.UtcNow);
            this.log = log ?? (_ => { });
            Window = window ?? DefaultWindow;
        }

        public async Task<InstallNotifyOutcome> NotifyAsync(string storeId, FilterAppUpsertResult upsert, Func<Task> send)
        {
            if (upsert == FilterAppUpsertResult.Unchanged)
            {
                return InstallNotifyOutcome.SkippedSameToken;
            }

            var key = storeId ?? string.Empty;
            var now = clock();

            // Reserve the slot before sending so two concurrent callbacks cannot both send.
            lock (sync)
            {
                DateTimeOffset previous;
                if (lastSent.TryGetValue(key, out previous) && now - previous < Window)
                {
                    return InstallNotifyOutcome.SkippedRecent;
                }

                lastSent[key] = now;
            }

            try
            {
                await send();
                return InstallNotifyOutcome.Sent;
            }
            catch (Exception e)
            {
                lock (sync)
                {
                    lastSent.Remove(key);
                }

                log("Install notification for store " + key + " failed: " + e.Message);
                return InstallNotifyOutcome.Failed;
            }
        }
    }
}
