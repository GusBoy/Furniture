namespace FilterApp.Application.Stores;

/// <summary>Who opened the app: the store and the BigCommerce user, from a verified callback.</summary>
public sealed record StoreSession(StoreHash Store, string UserId, string? Email);
