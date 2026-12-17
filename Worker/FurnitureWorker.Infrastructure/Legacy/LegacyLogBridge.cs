using Microsoft.Extensions.Logging;
using LegacyProgram = FurnitureService.Program;

namespace FurnitureWorker.Infrastructure.Legacy;

/// <summary>
/// Sends the job code's Program.LogIt(type, message, suffix) to ILogger under the category "FurnitureService.Legacy",
/// with the type and the suffix as scope values (LegacyType, LegacySuffix) so nlog.config can keep the legacy file names
/// logs/{date}/{date}-{type}-{suffix}.log. Info → Information, Warning → Warning, Error → Error, Verbose → Debug.
/// </summary>
public static class LegacyLogBridge
{
    public const string Category = "FurnitureService.Legacy";

    public static void Connect(ILoggerFactory loggerFactory) => throw new NotImplementedException();

    public static void Disconnect() => LegacyProgram.Sink = null;
}
