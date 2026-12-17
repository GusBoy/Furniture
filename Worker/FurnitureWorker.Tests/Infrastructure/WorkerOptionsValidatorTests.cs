using FurnitureWorker.Application.Options;

namespace FurnitureWorker.Tests.Infrastructure;

public sealed class WorkerOptionsValidatorTests
{
    private static Microsoft.Extensions.Options.ValidateOptionsResult Validate(WorkerOptions options) =>
        new WorkerOptionsValidator().Validate(null, options);

    [Fact]
    public void Empty_settings_are_valid_no_API_and_no_job_time() =>
        Assert.True(Validate(new WorkerOptions()).Succeeded);

    [Fact]
    public void A_full_legacy_setup_is_valid()
    {
        var options = new WorkerOptions { ApiUrl = "http://localhost:8090", ClientKey = "k", RunOnStart = "ExportRemap, FillComplexSku" };
        options.Schedule["AllProcessImportAndExport"] = "02:00";
        options.Schedule["ExportBigCommerceTime"] = "";

        Assert.True(Validate(options).Succeeded);
    }

    [Fact]
    public void A_job_time_that_is_not_a_time_is_named()
    {
        var options = new WorkerOptions();
        options.Schedule["AllProcessImportAndExport"] = "two o'clock";

        var result = Validate(options);

        Assert.True(result.Failed);
        Assert.Contains("AllProcessImportAndExport", result.FailureMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void An_API_without_a_key_is_refused()
    {
        var result = Validate(new WorkerOptions { ApiUrl = "http://localhost:8090" });

        Assert.True(result.Failed);
        Assert.Contains("ClientKey", result.FailureMessage, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("localhost:8090")]
    [InlineData("ftp://localhost:8090")]
    [InlineData("not a url")]
    public void An_API_address_that_is_not_an_http_URL_is_refused(string url) =>
        Assert.True(Validate(new WorkerOptions { ApiUrl = url, ClientKey = "k" }).Failed);

    [Fact]
    public void Unknown_start_jobs_are_named()
    {
        var result = Validate(new WorkerOptions { RunOnStart = "FillComplexSku,Nope" });

        Assert.True(result.Failed);
        Assert.Contains("Nope", result.FailureMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void Every_problem_is_listed_at_once()
    {
        var options = new WorkerOptions { ApiUrl = "http://localhost:8090", RunOnStart = "Nope" };
        options.Schedule["CoasterLoadFromAPI"] = "x";

        Assert.Equal(3, Validate(options).Failures!.Count());
    }

    [Fact]
    public void A_service_name_is_required() =>
        Assert.True(Validate(new WorkerOptions { ServiceName = " " }).Failed);
}
