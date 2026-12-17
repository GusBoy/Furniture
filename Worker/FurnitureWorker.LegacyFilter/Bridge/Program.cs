using System;

// Replaces FurnitureService/Program.cs for the linked job code: the code still calls Program.LogIt(type, message, suffix),
// and the worker host routes those calls to ILogger (NLog writes them to logs/{date}/{date}-{type}-{suffix}.log, the
// legacy layout). Main, Start and Stop are gone: the .NET 10 host owns the process.
namespace FurnitureService
{
    public static class Program
    {
        public enum LogType
        {
            Info,
            Error,
            Warning,
            Verbose
        }

        /// <summary>Where legacy log lines go: (type, message, suffix). Set once by the host; null drops the lines (tests).</summary>
        public static Action<LogType, string, string> Sink { get; set; }

        public static void LogIt(LogType logtype, Exception pEx, string suffix = "")
        {
            LogIt(logtype, pEx == null ? string.Empty : pEx.ToString(), suffix);
        }

        public static void LogIt(LogType logtype, string message, string suffix = "")
        {
            try
            {
                Sink?.Invoke(logtype, message ?? string.Empty, suffix ?? string.Empty);
            }
            catch
            {
                // The legacy LogIt never threw (it swallowed IO errors); a logging failure must not stop a job.
            }
        }

        /// <summary>The legacy raw write (no header). Kept as a normal line: the header is now the log layout's job.</summary>
        public static void LogItRaw(LogType logtype, string message, string suffix = "")
        {
            LogIt(logtype, message, suffix);
        }
    }
}
