using Microsoft.Extensions.Logging;

namespace FurnitureWorker.Application.Boxes;

/// <summary>
/// The boxes of every SKU in memory, for GetBoxes (the legacy static WorkController.skuBoxesDTOs). A reload swaps the
/// whole list at once: callers see the old list until the new one is ready, and a failed reload keeps the old list
/// (the legacy code cleared the list first, so a failure left it empty).
/// </summary>
public sealed partial class SkuBoxCache(ISkuBoxSource source, ILogger<SkuBoxCache> logger)
{
    private volatile IReadOnlyList<SkuBox>? snapshot;

    public bool IsLoaded => snapshot is not null;

    public int Count => snapshot?.Count ?? 0;

    /// <summary>The boxes whose ComplexSku is one of <paramref name="skus"/> (exact match), in cache order; empty when not loaded.</summary>
    public IReadOnlyList<SkuBox> Find(IReadOnlyCollection<string> skus) => throw new NotImplementedException();

    /// <summary>Reloads from the database. Returns false (and logs) when the load fails; never throws but for cancellation.</summary>
    public Task<bool> ReloadAsync(CancellationToken cancellationToken) => throw new NotImplementedException();
}
