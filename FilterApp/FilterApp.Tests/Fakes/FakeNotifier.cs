using FilterApp.Application.Abstractions;
using FilterApp.Application.Stores;

namespace FilterApp.Tests.Fakes;

public sealed class FakeNotifier : IAppInstalledNotifier
{
    public bool Fail { get; set; }

    public List<StoreRecord> Sent { get; } = [];

    public Task SendAsync(StoreRecord installation, CancellationToken cancellationToken)
    {
        if (Fail)
        {
            throw new InvalidOperationException("smtp down");
        }

        Sent.Add(installation);
        return Task.CompletedTask;
    }
}
