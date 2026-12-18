namespace FurnitureWorker.Hosting;

/// <summary>
/// What a worker host is made of. <see cref="AddJobs"/> registers the job bodies, the box source and the filter ports;
/// <see cref="ServesBoxes"/> maps GetBoxes and the box-cache readiness check (the furniture part of the Work API).
/// </summary>
/// <param name="DefaultServiceName">The Windows service name when Worker:ServiceName is empty.</param>
/// <param name="ConfigFileName">The file the job code reads its legacy settings from ("{host}.dll.config").</param>
/// <param name="WindowsService">
/// True: the host can run as a Windows service (the full worker, beside the old service on Windows). False: a plain
/// generic host for Linux and Docker, stopped by SIGTERM (the filter-only worker).
/// </param>
/// <param name="UsesLegacyDatabase">
/// True: the jobs read the SQL Server database, so the legacy config file must have AshleySql. False: the filter-only worker,
/// whose store records are in PostgreSQL (ConnectionStrings:Filters, AD-F6).
/// </param>
public sealed record WorkerHostParts(
    string DefaultServiceName, string ConfigFileName, Action<IServiceCollection> AddJobs, bool ServesBoxes,
    bool WindowsService = true, bool UsesLegacyDatabase = true);
