using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using Backend.Diagnostics;

namespace App.Services;

/// <summary>
/// Central place for problems detected by the app. Every report is written to the log file and
/// kept for the diagnostics dialog. Can be called from any thread.
/// </summary>
public sealed class DiagnosticsService(LogFile logFile)
{
    private const int MaximumEntries = 200;

    /// <summary>
    /// Gets the reported entries, oldest first. Only changed on the UI thread.
    /// </summary>
    public ObservableCollection<DiagnosticEntry> Entries { get; } = [];

    /// <summary>
    /// Gets the folder containing the log files, e.g. to show it to the user.
    /// </summary>
    public string LogDirectory => logFile.LogDirectory;

    public void Report(DiagnosticEntry entry, Exception? exception = null)
    {
        string details = entry.TechnicalDetails is null ? string.Empty : $" ({entry.TechnicalDetails})";
        logFile.Write(entry.Severity.ToString(), entry.Source ?? entry.Category.ToString(), $"{entry.Code}: {entry.Message}{details}", exception);

        MainThread.BeginInvokeOnMainThread(() =>
        {
            Entries.Add(entry);

            if (Entries.Count > MaximumEntries)
            {
                Entries.RemoveAt(0);
            }
        });
    }

    /// <summary>
    /// Reports an exception. The calling method is recorded as source automatically.
    /// </summary>
    public void ReportException(string code, DiagnosticCategory category, string message, Exception exception,
        string? operation = null, DiagnosticSeverity severity = DiagnosticSeverity.Error, [CallerMemberName] string source = "")
    {
        Report(new DiagnosticEntry(code, severity, category, message, exception.Message, operation, source), exception);
    }
}