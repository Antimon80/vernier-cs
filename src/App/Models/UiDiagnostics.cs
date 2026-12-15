using System.Collections.ObjectModel;
using App.Services;
using Backend.Diagnostics;

namespace App.Models;

public sealed record UiDiagnostics(
    string Severity,
    string Category,
    string Code,
    string Message,
    string TechnicalDetails)
{
    /// <summary>
    /// Adds the entries in the language of the app.
    /// </summary>
    internal static void AddDiagnostics(ObservableCollection<UiDiagnostics> deviceDiagnostics, IEnumerable<DiagnosticEntry> diagnostics)
    {
        foreach (DiagnosticEntry diagnostic in diagnostics)
        {
            deviceDiagnostics.Add(new UiDiagnostics(
                Severity: DiagnosticTexts.GetSeverity(diagnostic.Severity),
                Category: DiagnosticTexts.GetCategory(diagnostic.Category),
                Code: diagnostic.Code,
                Message: DiagnosticTexts.GetMessage(diagnostic),
                TechnicalDetails: diagnostic.TechnicalDetails ?? string.Empty
            ));
        }
    }
}