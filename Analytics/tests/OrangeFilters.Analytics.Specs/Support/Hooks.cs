using DotNet.Testcontainers.Containers;
using Reqnroll;

namespace OrangeFilters.Analytics.Specs.Support;

[Binding]
public sealed class Hooks(IngestWorld world, JobsWorld jobs, ScreenWorld screens, ConsoleWorld console)
{
    [BeforeScenario(Order = 0)]
    public static Task ResetDatabaseAsync() => Database.ResetAsync();

    [AfterScenario]
    public async Task CleanUpAsync()
    {
        // a scenario that failed while the database was paused must not leave it paused for the next one
        if (Database.Container.State == TestcontainersStates.Paused) await Database.Container.UnpauseAsync();
        await world.DisposeAsync();
        await jobs.DisposeAsync();
        await screens.DisposeAsync();
        await console.DisposeAsync();
    }
}
