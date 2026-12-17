namespace OrangeFilters.ConsoleApp;

/// <summary>
/// A public type of the console's assembly, for WebApplicationFactory in the specs. The console's own Program stays internal, so it
/// does not clash with the ingest's Program in the specs project, which references both.
/// </summary>
public sealed class ConsoleEntry
{
    private ConsoleEntry()
    {
    }
}
