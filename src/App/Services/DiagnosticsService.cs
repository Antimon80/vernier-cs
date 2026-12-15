using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using Backend.Diagnostics;
using Backend.Discovery;
using CommunityToolkit.Mvvm.ComponentModel;

namespace App.Services;

/// <summary>
/// Central place for problems. Reports from the app are kept for the diagnostics dialog;
/// entries of the device manager and the current device are observed. Everything is written to
/// the log file, and new warnings or errors set <see cref="HasUnseenProblems"/>.
/// </summary>
public sealed partial class DiagnosticsService : ObservableObject
{
    private const int MaximumEntries = 200;

    private readonly LogFile _logFile;
    private readonly DeviceConnection _deviceConnection;

    /// <summary>
    /// Diagnostics of the device currently observed; changes when the device changes.
    /// </summary>
    private DiagnosticLog? _observedDeviceLog;

    public DiagnosticsService(LogFile logFile, DeviceManager deviceManager, DeviceConnection deviceConnection)
    {
        _logFile = logFile ?? throw new ArgumentNullException(nameof(logFile));
        _deviceConnection = deviceConnection ?? throw new ArgumentNullException(nameof(deviceConnection));

        deviceManager.Diagnostics.DiagnosticAdded += OnBackendDiagnosticAdded;

        _deviceConnection.CurrentDeviceChanged += ObserveCurrentDevice;
        ObserveCurrentDevice();
    }

    /// <summary>
    /// Gets the entries reported by the app, oldest first. Only changed on the UI thread.
    /// Backend entries are read directly from their logs by the diagnostics dialog.
    /// </summary>
    public ObservableCollection<DiagnosticEntry> Entries { get; } = [];

    /// <summary>
    /// Gets the folder containing the log files, e.g. to show it to the user.
    /// </summary>
    public string LogDirectory => _logFile.LogDirectory;

    /// <summary>
    /// Gets whether a warning or error was added since the diagnostics were last looked at.
    /// Only changed on the UI thread.
    /// </summary>
    [ObservableProperty]
    public partial bool HasUnseenProblems { get; private set; }

    /// <summary>
    /// Call when the user has looked at the diagnostics.
    /// </summary>
    public void MarkSeen()
    {
        HasUnseenProblems = false;
    }

    public void Report(DiagnosticEntry entry, Exception? exception = null)
    {
        Write(entry, exception);

        MainThread.BeginInvokeOnMainThread(() =>
        {
            Entries.Add(entry);

            if (Entries.Count > MaximumEntries)
            {
                Entries.RemoveAt(0);
            }

            MarkIfProblem(entry);
        });
    }

    /// <summary>
    /// Reports an exception. The calling method is recorded as source automatically.
    /// </summary>
    /// <param name="message">English text for the log file; the diagnostics dialog shows a translation if there is one for <paramref name="code"/>.</param>
    /// <param name="messageArguments">Values for the placeholders of the translated text, e.g. the device name.</param>
    public void ReportException(string code, DiagnosticCategory category, string message, Exception exception,
        string? operation = null, DiagnosticSeverity severity = DiagnosticSeverity.Error,
        IReadOnlyList<string>? messageArguments = null, [CallerMemberName] string source = "")
    {
        Report(new DiagnosticEntry(code, severity, category, message, exception.Message, operation, source,
            MessageArguments: messageArguments), exception);
    }

    private void ObserveCurrentDevice()
    {
        if (_observedDeviceLog is not null)
        {
            _observedDeviceLog.DiagnosticAdded -= OnBackendDiagnosticAdded;
        }

        _observedDeviceLog = _deviceConnection.CurrentDevice?.Diagnostics;

        if (_observedDeviceLog is not null)
        {
            _observedDeviceLog.DiagnosticAdded += OnBackendDiagnosticAdded;
        }
    }

    /// <summary>
    /// Called on any thread when the device manager or the device adds an entry.
    /// </summary>
    private void OnBackendDiagnosticAdded(DiagnosticEntry entry)
    {
        Write(entry, exception: null);
        MainThread.BeginInvokeOnMainThread(() => MarkIfProblem(entry));
    }

    private void MarkIfProblem(DiagnosticEntry entry)
    {
        if (entry.Severity >= DiagnosticSeverity.Warning)
        {
            HasUnseenProblems = true;
        }
    }

    private void Write(DiagnosticEntry entry, Exception? exception)
    {
        string details = entry.TechnicalDetails is null ? string.Empty : $"({entry.TechnicalDetails})";

        _logFile.Write(entry.Severity.ToString(), entry.Source ?? entry.Category.ToString(),
            $"{entry.Code}: {entry.Message}{details}", exception);
    }
}