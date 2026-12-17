namespace FilterApp.Application.Stores;

/// <summary>What saving an installation did to the store record (same values as the legacy FilterAppUpsertResult).</summary>
public enum UpsertOutcome
{
    Inserted = 0,
    TokenChanged = 1,
    Unchanged = 2,
}
