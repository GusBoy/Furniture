namespace FurnitureWorker.Application.Work;

/// <summary>The texts the Work API answers with. The callers compare some of them, so they are the legacy texts.</summary>
public static class WorkMessages
{
    public const string AccessDenied = "Access denied for this domain";
    public const string NotFound = "Can not find domain";
    public const string Executed = "Executed";
    public const string NotRunning = "Not running";
    public const string RunningSince = "Running since ";
    public const string DomainsError = "Can't find GetDomains";

    /// <summary>Instead of the exception message the legacy API returned (it could show server and SQL details).</summary>
    public const string ServiceError = "Service error";
}
