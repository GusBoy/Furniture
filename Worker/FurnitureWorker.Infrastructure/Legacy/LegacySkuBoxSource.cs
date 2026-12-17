using FurnitureDatabase;
using FurnitureDatabase.Model;
using FurnitureWorker.Application.Boxes;

namespace FurnitureWorker.Infrastructure.Legacy;

/// <summary>The legacy box query (FDatabase.GetSkuBoxesDTOAll over ProductImported).</summary>
public sealed class LegacySkuBoxSource : ISkuBoxSource
{
    public Task<IReadOnlyList<SkuBox>> LoadAllAsync(CancellationToken cancellationToken) =>
        // The legacy query is synchronous; keep it off the caller's thread.
        Task.Run<IReadOnlyList<SkuBox>>(() => new FDatabase().GetSkuBoxesDTOAll().Select(ToSkuBox).ToList(), cancellationToken);

    internal static SkuBox ToSkuBox(SkuBoxesDTO row) => new(row.ComplexSku, row.Category, row.Boxes, row.IsAssembly);
}
