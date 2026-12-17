using Microsoft.Extensions.Logging;

namespace FurnitureWorker.Application.Boxes;

/// <summary>
/// The boxes of every SKU in memory, for GetBoxes (the legacy static WorkController.skuBoxesDTOs). A reload swaps the
/// whole list at once: callers see the old list until the new one is ready, and a failed reload keeps the old list
/// (the legacy code cleared the list first, so a failure left it empty).
/// </summary>
public sealed partial class SkuBoxCache(ISkuBoxSource source, ILogger<SkuBoxCache> logger)
{
    private volatile SkuBox[]? snapshot;

    public bool IsLoaded => snapshot is not null;

    public int Count => snapshot?.Length ?? 0;

    /// <summary>The boxes whose ComplexSku is one of <paramref name="skus"/> (exact match), in cache order; empty when not loaded.</summary>
    public IReadOnlyList<SkuBox> Find(IReadOnlyCollection<string> skus)
    {
        ArgumentNullException.ThrowIfNull(skus);
        var list = snapshot;
        if (list is null || skus.Count == 0)
        {
            return [];
        }

        var wanted = new HashSet<string>(skus, StringComparer.Ordinal);
        return list.Where(b => b.ComplexSku is { } sku && wanted.Contains(sku)).ToArray();
    }

    /// <summary>Reloads from the database. Returns false (and logs) when the load fails; never throws but for cancellation.</summary>
    public async Task<bool> ReloadAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            var rows = await source.LoadAllAsync(cancellationToken).ConfigureAwait(false);
            snapshot = rows.ToArray();
            LogLoaded(rows.Count);
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
#pragma warning disable CA1031 // A failed load keeps the last list; the API answers "not found" until a load works.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            LogLoadFailed(ex, Count);
            return false;
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Loaded the boxes of {Count} SKUs")]
    private partial void LogLoaded(int count);

    [LoggerMessage(Level = LogLevel.Error, Message = "Could not load the SKU boxes; keeping the last list ({Count} SKUs)")]
    private partial void LogLoadFailed(Exception exception, int count);
}
