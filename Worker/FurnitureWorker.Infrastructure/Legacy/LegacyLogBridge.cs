using Microsoft.Extensions.Logging;
using LegacyProgram = FurnitureService.Program;

namespace FurnitureWorker.Infrastructure.Legacy;

/// <summary>
/// Sends the job code's Program.LogIt(type, message, suffix) to ILogger under the category "FurnitureService.Legacy",
/// with the type and the suffix as scope values (LegacyType, LegacySuffix) so nlog.config can keep the legacy file names
/// logs/{date}/{date}-{type}-{suffix}.log. Info → Information, Warning → Warning, Error → Error, Verbose → Debug.
/// </summary>
public static partial class LegacyLogBridge
{
    public const string Category = "FurnitureService.Legacy";

    public static void Connect(ILoggerFactory loggerFactory)
    {
        ArgumentNullException.ThrowIfNull(loggerFactory);
        var logger = loggerFactory.CreateLogger(Category);
        LegacyProgram.Sink = (type, message, suffix) =>
        {
            var level = LevelOf(type);
            if (!logger.IsEnabled(level))
            {
                return;
            }

            KeyValuePair<string, object?>[] scope =
            [
                new("LegacyType", type.ToString()),
                new("LegacySuffix", suffix),
            ];
            using (logger.BeginScope(scope))
            {
                Write(logger, level, message);
            }
        };
    }

    public static void Disconnect() => LegacyProgram.Sink = null;

    private static LogLevel LevelOf(LegacyProgram.LogType type) => type switch
    {
        LegacyProgram.LogType.Error => LogLevel.Error,
        LegacyProgram.LogType.Warning => LogLevel.Warning,
        LegacyProgram.LogType.Verbose => LogLevel.Debug,
        _ => LogLevel.Information,
    };

    [LoggerMessage(Message = "{LegacyMessage}")]
    private static partial void Write(ILogger logger, LogLevel level, string legacyMessage);
}
