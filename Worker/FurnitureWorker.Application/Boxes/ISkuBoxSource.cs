namespace FurnitureWorker.Application.Boxes;

/// <summary>Reads every SKU's boxes (the legacy FDatabase.GetSkuBoxesDTOAll query).</summary>
public interface ISkuBoxSource
{
    Task<IReadOnlyList<SkuBox>> LoadAllAsync(CancellationToken cancellationToken);
}
