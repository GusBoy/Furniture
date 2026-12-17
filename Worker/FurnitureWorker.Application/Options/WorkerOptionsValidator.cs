using FurnitureWorker.Application.Jobs;
using FurnitureWorker.Application.Scheduling;
using Microsoft.Extensions.Options;

namespace FurnitureWorker.Application.Options;

/// <summary>Stops the worker at start, with every problem listed, instead of failing on the first timer.</summary>
public sealed class WorkerOptionsValidator : IValidateOptions<WorkerOptions>
{
    public ValidateOptionsResult Validate(string? name, WorkerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var problems = new List<string>();

        foreach (var (key, value) in options.Schedule)
        {
            if (!JobTime.TryParse(value, out _))
            {
                problems.Add($"Worker:Schedule:{key} ({key} in the legacy config) is not a time such as 02:30.");
            }
        }

        if (!string.IsNullOrWhiteSpace(options.ApiUrl))
        {
            if (!Uri.TryCreate(options.ApiUrl.Trim(), UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                problems.Add("Worker:ApiUrl (ServiceApiUrl in the legacy config) must be an http or https URL such as http://localhost:8090.");
            }

            if (string.IsNullOrEmpty(options.ClientKey))
            {
                problems.Add("Worker:ClientKey (SecretKeyToRunFurnitureService in the legacy config) is required when the API is on.");
            }
        }

        var unknown = StartupPlan.Create(options.RunOnStart).Unknown;
        if (unknown.Count > 0)
        {
            problems.Add($"Worker:RunOnStart (RunActionOnStart in the legacy config) names unknown jobs: {string.Join(", ", unknown)}.");
        }

        if (string.IsNullOrWhiteSpace(options.ServiceName))
        {
            problems.Add("Worker:ServiceName must not be empty.");
        }

        return problems.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(problems);
    }
}
