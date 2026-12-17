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
