using Microsoft.Extensions.Logging;

namespace App.Services;

/// <summary>
/// Connects <see cref="LogFile"/> to the standard logging system, so everything the backend logs
/// through <see cref="ILogger"/> (warnings, errors, information) also ends up in the log file.
/// </summary>
public sealed class FileLoggerProvider(LogFile logFile) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => new FileLogger(logFile, categoryName);

    public void Dispose()
    {

    }

    private sealed class FileLogger(LogFile logFile, string category) : ILogger
    {
        private readonly string _source = category[(category.LastIndexOf('.') + 1)..];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            logFile.Write(logLevel.ToString(), _source, formatter(state, exception), exception);
        }
    }
}