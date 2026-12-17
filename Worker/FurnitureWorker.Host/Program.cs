using FurnitureWorker.Host;
using FurnitureWorker.Hosting;

// --prepare-config does its work and exits; it runs first so relative paths mean the folder it was typed in.
if (HostCommands.PrepareConfig(args, Console.Out, Console.Error) is { } prepared)
{
    return prepared;
}

// The legacy service set its working directory to the exe folder (the job code uses relative paths); so does the worker.
Directory.SetCurrentDirectory(AppContext.BaseDirectory);

// --run-once does its work and exits; anything else runs the service.

var builder = WebApplication.CreateBuilder(args);
builder.AddFurnitureWorker(FullWorker.Parts);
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
