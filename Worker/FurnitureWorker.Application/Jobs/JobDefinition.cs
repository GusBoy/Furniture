namespace FurnitureWorker.Application.Jobs;

/// <summary>One job of the legacy service, as RunIt wired it.</summary>
/// <param name="Name">The name used in RunActionOnStart (and now in --run-once).</param>
/// <param name="TimeKey">The legacy time setting (appSettings key, now Worker:Schedule:{key}); null when the job had no timer.</param>
/// <param name="LongPeriod">The FSTask "useLongPeriod" flag: the time's minutes are a delay, not a time of day.</param>
/// <param name="Repeats">The job body restarted its own timer, so after a run it waits for the next time again.</param>
/// <param name="Scheduled">Started on its timer when RunActionOnStart is empty (the normal service mode).</param>
public sealed record JobDefinition(string Name, string? TimeKey, bool LongPeriod, bool Repeats, bool Scheduled);
