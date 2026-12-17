using FurnitureWorker.Host.Hosting;

// The legacy service set its working directory to the exe folder (the job code uses relative paths); so does the worker.
Directory.SetCurrentDirectory(AppContext.BaseDirectory);

// --prepare-config and --run-once do their work and exit; anything else runs the service.
if (HostCommands.PrepareConfig(args, Console.Out, Console.Error) is { } prepared)
{
    return prepared;
}

var builder = WebApplication.CreateBuilder(args);
builder.AddFurnitureWorker();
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
