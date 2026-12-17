using FurnitureWorker.Infrastructure.Legacy;
using Microsoft.Extensions.Logging;
using LegacyProgram = FurnitureService.Program;

namespace FurnitureWorker.Tests.Infrastructure;

[CollectionDefinition(nameof(LegacyLogGroup), DisableParallelization = true)]
public sealed class LegacyLogGroup;

/// <summary>Program.Sink is static, so these tests do not run in parallel with each other or the web tests.</summary>
[Collection(nameof(LegacyLogGroup))]
public sealed class LegacyLogBridgeTests : IDisposable
{
    private readonly RecordingProvider provider = new();
    private readonly ILoggerFactory factory;

    public LegacyLogBridgeTests()
    {
        factory = LoggerFactory.Create(b => b.AddProvider(provider).SetMinimumLevel(LogLevel.Trace));
        LegacyLogBridge.Connect(factory);
    }

    public void Dispose()
    {
        LegacyLogBridge.Disconnect();
        factory.Dispose();
    }

    [Theory]
    [InlineData(LegacyProgram.LogType.Info, LogLevel.Information)]
    [InlineData(LegacyProgram.LogType.Warning, LogLevel.Warning)]
    [InlineData(LegacyProgram.LogType.Error, LogLevel.Error)]
    [InlineData(LegacyProgram.LogType.Verbose, LogLevel.Debug)]
    public void The_legacy_types_become_log_levels(LegacyProgram.LogType type, LogLevel level)
    {
        LegacyProgram.LogIt(type, "hello", "Coaster");

        var entry = Assert.Single(provider.Entries);
        Assert.Equal(LegacyLogBridge.Category, entry.Category);
        Assert.Equal(level, entry.Level);
        Assert.Equal("hello", entry.Message);
        Assert.Equal(type.ToString(), entry.Scope["LegacyType"]);
        Assert.Equal("Coaster", entry.Scope["LegacySuffix"]);
    }

    [Fact]
    public void An_exception_is_logged_with_its_text()
    {
        LegacyProgram.LogIt(LegacyProgram.LogType.Error, new InvalidOperationException("boom"), "Feed");

        Assert.Contains("boom", Assert.Single(provider.Entries).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void After_disconnecting_nothing_is_logged_and_nothing_fails()
    {
        LegacyLogBridge.Disconnect();

        LegacyProgram.LogIt(LegacyProgram.LogType.Info, "hello", "x");

        Assert.Empty(provider.Entries);
    }

    internal sealed record Entry(string Category, LogLevel Level, string Message, IReadOnlyDictionary<string, object?> Scope);

    internal sealed class RecordingProvider : ILoggerProvider
    {
        public List<Entry> Entries { get; } = [];

        public ILogger CreateLogger(string categoryName) => new Logger(this, categoryName);

        public void Dispose()
        {
        }

        private sealed class Logger(RecordingProvider owner, string category) : ILogger
        {
            private readonly Stack<IReadOnlyDictionary<string, object?>> scopes = new();

            public IDisposable BeginScope<TState>(TState state)
                where TState : notnull
            {
                var values = state is IEnumerable<KeyValuePair<string, object?>> pairs
                    ? pairs.ToDictionary(p => p.Key, p => p.Value)
                    : new Dictionary<string, object?>();
                scopes.Push(values);
                return new Pop(scopes);
            }

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                var scope = scopes.SelectMany(s => s).GroupBy(p => p.Key).ToDictionary(g => g.Key, g => g.First().Value);
                lock (owner.Entries)
                {
                    owner.Entries.Add(new Entry(category, logLevel, formatter(state, exception), scope));
                }
            }

            private sealed class Pop(Stack<IReadOnlyDictionary<string, object?>> scopes) : IDisposable
            {
                public void Dispose() => scopes.Pop();
            }
        }
    }
}
