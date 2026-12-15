
namespace Backend.Diagnostics;

/// <summary>
/// Severity of a diagnostic entry produced by the backend.
/// </summary>
public enum DiagnosticSeverity
{
    Information,
    Warning,
    Error,
    Critical
}

/// <summary>
/// Broad area in which a diagnostic occured.
/// </summary>
public enum DiagnosticCategory
{
    Discovery,
    Connection,
    Initialization,
    Calibration,
    Measurement,
    DataProcessing,
    Files,
    Unexpected
}

/// <summary>
/// Structured diagnostic information that can be displayed
/// or exported by the GUI
/// </summary>
public sealed record DiagnosticEntry(
    string Code,
    DiagnosticSeverity Severity,
    DiagnosticCategory Category,
    string Message,
    string? TechnicalDetails = null,
    string? Operation = null,
    string? Source = null,
    DateTimeOffset? Timestamp = null,
    IReadOnlyList<string>? MessageArguments = null)
{
    public DateTimeOffset OccurredAt { get; } = Timestamp ?? DateTimeOffset.UtcNow;
}