namespace FilterApp.Application.Stores;

/// <summary>The installed store as the app knows it: what is needed to call the BigCommerce API for it.</summary>
public sealed record StoreRecord(StoreHash Store, string ClientId, string AccessToken, string? UserId, string? UserEmail)
{
    /// <summary>The legacy table allowed empty tokens; such a record cannot call the API.</summary>
    public bool CanCallApi => !string.IsNullOrEmpty(ClientId) && !string.IsNullOrEmpty(AccessToken);
}
