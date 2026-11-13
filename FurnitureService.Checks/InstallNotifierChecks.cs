using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FilterAppWeb.Helper;
using FurnitureDatabase;

namespace FurnitureService.Checks
{
    internal static class InstallNotifierChecks
    {
        public static void Run(Action<string, bool> check)
        {
            var now = new DateTimeOffset(2026, 11, 10, 12, 0, 0, TimeSpan.Zero);
            var logs = new List<string>();
            var notifier = new InstallNotifier(() => now, null, logs.Add);

            var sent = 0;
            Func<Task> send = () => { Interlocked.Increment(ref sent); return Task.FromResult(true); };
            Func<string, FilterAppUpsertResult, InstallNotifyOutcome> notify = (store, r) => notifier.NotifyAsync(store, r, send).GetAwaiter().GetResult();

            check("notify: default window is 10 minutes", InstallNotifier.DefaultWindow == TimeSpan.FromMinutes(10) && notifier.Window == TimeSpan.FromMinutes(10));

            check("notify: a new install sends one email", notify("s1", FilterAppUpsertResult.Inserted) == InstallNotifyOutcome.Sent && sent == 1);
            check("notify: repeated callback with the same token sends nothing",
                notify("s1", FilterAppUpsertResult.Unchanged) == InstallNotifyOutcome.SkippedSameToken && sent == 1);

            now = now.AddMinutes(1);
            check("notify: changed token within 10 minutes of the last email is skipped",
                notify("s1", FilterAppUpsertResult.TokenChanged) == InstallNotifyOutcome.SkippedRecent && sent == 1);

            now = new DateTimeOffset(2026, 11, 10, 12, 9, 59, TimeSpan.Zero);
            check("notify: 9 min 59 s after the email is still skipped", notify("s1", FilterAppUpsertResult.TokenChanged) == InstallNotifyOutcome.SkippedRecent && sent == 1);

            now = new DateTimeOffset(2026, 11, 10, 12, 10, 0, TimeSpan.Zero);
            check("notify: exactly 10 minutes later a reinstall sends again", notify("s1", FilterAppUpsertResult.TokenChanged) == InstallNotifyOutcome.Sent && sent == 2);

            check("notify: another store is independent of the window", notify("s2", FilterAppUpsertResult.Inserted) == InstallNotifyOutcome.Sent && sent == 3);
            check("notify: store ids compare case-insensitively",
                notify("S2", FilterAppUpsertResult.TokenChanged) == InstallNotifyOutcome.SkippedRecent && sent == 3);

            // A failing sender must not throw into the install and must not block a retry.
            var failing = new InstallNotifier(() => now, null, logs.Add);
            var attempts = 0;
            Func<Task> flaky = () => { attempts++; if (attempts == 1) throw new Exception("smtp down"); return Task.FromResult(true); };
            logs.Clear();
            var first = failing.NotifyAsync("f1", FilterAppUpsertResult.Inserted, flaky).GetAwaiter().GetResult();
            check("notify: failed send is reported, not thrown, and logged", first == InstallNotifyOutcome.Failed && logs.Count == 1 && logs[0].Contains("f1") && logs[0].Contains("smtp down"));
            var retry = failing.NotifyAsync("f1", FilterAppUpsertResult.Inserted, flaky).GetAwaiter().GetResult();
            check("notify: after a failed send the next callback may send", retry == InstallNotifyOutcome.Sent && attempts == 2);

            // An asynchronous failure (awaited task faults) behaves the same way.
            var asyncFail = new InstallNotifier(() => now, null, logs.Add);
            var asyncResult = asyncFail.NotifyAsync("a1", FilterAppUpsertResult.Inserted, async () => { await Task.Delay(1); throw new Exception("late"); }).GetAwaiter().GetResult();
            check("notify: a faulted send task is Failed too", asyncResult == InstallNotifyOutcome.Failed);

            // The double-callback case: many callbacks at once for one install, only one email.
            var racing = new InstallNotifier(() => now, null, logs.Add);
            var raceSent = 0;
            Func<Task> slow = async () => { await Task.Delay(50); Interlocked.Increment(ref raceSent); };
            var outcomes = Task.WhenAll(Enumerable.Range(0, 10).Select(_ => Task.Run(() => racing.NotifyAsync("race", FilterAppUpsertResult.Inserted, slow)))).GetAwaiter().GetResult();
            check("notify: 10 simultaneous callbacks send exactly one email", raceSent == 1 && outcomes.Count(o => o == InstallNotifyOutcome.Sent) == 1
                && outcomes.Count(o => o == InstallNotifyOutcome.SkippedRecent) == 9);
        }
    }
}
