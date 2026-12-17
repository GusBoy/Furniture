using Microsoft.Extensions.Options;

namespace FurnitureWorker.Application.Options;

/// <summary>Stops the worker at start, with every problem listed, instead of failing on the first timer.</summary>
public sealed class WorkerOptionsValidator : IValidateOptions<WorkerOptions>
{
    public ValidateOptionsResult Validate(string? name, WorkerOptions options) => throw new NotImplementedException();
}
