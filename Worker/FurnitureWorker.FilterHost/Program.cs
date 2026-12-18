using FurnitureWorker.FilterHost;
using FurnitureWorker.Hosting;

// --prepare-config does its work and exits; it runs first so relative paths mean the folder it was typed in.
if (HostCommands.PrepareConfig(args, FilterWorker.ConfigFile, Console.Out, Console.Error) is { } prepared)
{
    return prepared;
}

// The legacy filter code uses relative paths from the exe folder, as the old service did.
Directory.SetCurrentDirectory(AppContext.BaseDirectory);

var builder = WebApplication.CreateBuilder(args);

// migrate: schema filters in PostgreSQL (owner login), then exit. Runs before the store check, which needs the schema.
if (await FilterStoreHosting.MigrateAsync(args, builder.Configuration, Console.Out, Console.Error).ConfigureAwait(false) is { } migrated)
{
    return migrated;
}

// Registered before the jobs, so the filter ports read PostgreSQL and not the SQL Server default (AD-F6).
builder.AddFilterStore();
builder.AddFurnitureWorker(FilterWorker.Parts);
FilterWorker.UseSandboxApi(builder.Configuration);
var app = builder.Build();

if (HostCommands.RunOnceNames(args) is { } names)
{
    return await HostCommands.RunOnceAsync(app, names).ConfigureAwait(false);
}

app.UseFurnitureWorker();
await app.RunAsync().ConfigureAwait(false);
return 0;

/// <summary>Entry point; public for WebApplicationFactory in the integration tests.</summary>
public partial class Program;
