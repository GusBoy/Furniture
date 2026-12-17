using Shipper.Application.Shipments;

namespace Shipper.Web.Models;

/// <summary>A page with one message, used for install results, refusals and errors the merchant can see.</summary>
public sealed record MessageViewModel(string Message);

/// <summary>The furniture app page: who is signed in (the legacy page showed the same).</summary>
public sealed record StatusViewModel(string? Email);

/// <summary>The boats app page: the SKUs that ship on pallets, and the problems of the last import.</summary>
public sealed record SkusViewModel(string? Email, IReadOnlyList<StoredProduct> Products, IReadOnlyList<string> Errors)
{
    public string SkusInput => string.Join(",", Products.Select(p => p.Sku));
}

/// <summary>The posted SKU form.</summary>
public sealed class SkusForm
{
    public string? SkusInput { get; set; }
}
