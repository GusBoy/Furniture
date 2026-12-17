using FurnitureWorker.Application.Boxes;

namespace FurnitureWorker.Infrastructure.Legacy;

/// <summary>The filter-only service serves no boxes (GetBoxes is a furniture route), so the box cache stays empty.</summary>
public sealed class NoSkuBoxes : ISkuBoxSource
{
    public Task<IReadOnlyList<SkuBox>> LoadAllAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<SkuBox>>([]);
}
