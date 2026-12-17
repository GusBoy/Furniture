using FilterApp.Application.Abstractions;
using FilterApp.Application.Stores;

namespace FilterApp.Tests.Fakes;

/// <summary>Records what the app asked BigCommerce to do, in order ("token", "publish:create", "publish:update", "remove").</summary>
public sealed class RecordingStorefrontSetup : IStorefrontSetup
{
    public TokenCheck NextToken { get; set; } = TokenCheck.Unchanged;

    public bool PublishSucceeds { get; set; } = true;

    public bool RemoveSucceeds { get; set; } = true;

    public List<string> Calls { get; } = [];

    public Task<TokenCheck> EnsureTokenAsync(StoreRecord store, CancellationToken cancellationToken)
    {
        Calls.Add("token");
        return Task.FromResult(NextToken);
    }

    public Task<bool> PublishConfigAsync(StoreRecord store, bool createIfMissing, CancellationToken cancellationToken)
    {
        Calls.Add(createIfMissing ? "publish:create" : "publish:update");
        return Task.FromResult(PublishSucceeds);
    }

    public Task<bool> RemoveTagsAsync(StoreRecord store, CancellationToken cancellationToken)
    {
        Calls.Add("remove");
        return Task.FromResult(RemoveSucceeds);
    }
}
