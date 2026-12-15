using Microsoft.Extensions.Logging;

namespace Backend.Diagnostics;

/// <summary>
/// Thread-safe collection of diagnostic entries that reports every new entry through
/// <see cref="DiagnosticAdded"/>. Devices and the device manager each own one.
/// </summary>
public sealed class DiagnosticLog
{
    private readonly Lock _lock = new();
    private readonly List<DiagnosticEntry> _entries = [];

    /// <summary>
    /// Raised after an entry was added. May be raised on any thread, e.g. the measurement stream.
    /// </summary>
    public event Action<DiagnosticEntry>? DiagnosticAdded;

    /// <summary>
    /// Gets a snapshot of all entries, oldest first.
    /// </summary>
    public IReadOnlyList<DiagnosticEntry> Entries
    {
        get
        {
            lock (_lock)
            {
                return [.. _entries];
            }
        }
    }

    /// <summary>
    /// Adds an entry. If an exception and a logger are given, the exception is also logged.
    /// </summary>
    /// <param name="message">English text; the app may show a translation instead, found by <paramref name="code"/>.</param>
    /// <param name="messageArguments">Values for the placeholders of the translated text, e.g. the device name.</param>
    public DiagnosticEntry Add(string code, DiagnosticSeverity severity, DiagnosticCategory category,
        string message, string? technicalDetails = null, string? operation = null, string? source = null,
        Exception? exception = null, ILogger? logger = null, IReadOnlyList<string>? messageArguments = null)
    {
        DiagnosticEntry entry = new(
            Code: code,
            Severity: severity,
            Category: category,
            Message: message,
            TechnicalDetails: technicalDetails,
            Operation: operation,
            Source: source,
            MessageArguments: messageArguments);

        lock (_lock)
        {
            _entries.Add(entry);
        }

        if (exception is not null)
        {
            logger?.LogError(exception, "{Code}: {Message}. Details: {Details}", code, message, technicalDetails);
        }

        // Outside the lock: a listener must never be able to block other threads adding entries.
        DiagnosticAdded?.Invoke(entry);

        return entry;
    }

    /// <summary>
    /// Removes all entries of one category, e.g. before repeating an initialization.
    /// </summary>
    public void Clear(DiagnosticCategory category)
    {
        lock (_lock)
        {
            _entries.RemoveAll(entry => entry.Category == category);
        }
    }

    public void Clear()
    {
        lock (_lock)
        {
            _entries.Clear();
        }
    }
}