using FilterStoreTransfer;

using var cancel = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cancel.Cancel();
};

return await Transfer.RunAsync(args, Environment.GetEnvironmentVariable, Console.Out, Console.Error, cancel.Token).ConfigureAwait(false);
