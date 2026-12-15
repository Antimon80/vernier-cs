using System.Globalization;
using App.Resources.Strings;
using Backend.Diagnostics;

namespace App.Services;

/// <summary>
/// Texts of diagnostic entries in the language of the app. Translations are looked up by the
/// diagnostic code; if there is none, the English text of the backend is used.
/// </summary>
public static class DiagnosticTexts
{
    /// <summary>
    /// Returns the translated message, e.g. key "Diagnostic_DEVICE_CONNECTION_LOST" for code
    /// "DEVICE.CONNECTION.LOST". Placeholders {0}, {1}, … are filled from <see cref="DiagnosticEntry.MessageArguments"/>.
    /// </summary>
    public static string GetMessage(DiagnosticEntry entry)
    {
        string? format = AppResources.TryGetString("Diagnostic_" + entry.Code.Replace('.', '_'));

        if (format is null)
        {
            return entry.Message;
        }

        object?[] arguments = entry.MessageArguments is null ? [] : [.. entry.MessageArguments];

        try
        {
            return string.Format(CultureInfo.CurrentCulture, format, arguments);
        }
        catch (FormatException)
        {
            return entry.Message;
        }
    }

    public static string GetSeverity(DiagnosticSeverity severity)
    {
        return AppResources.TryGetString("DiagnosticSeverity_" + severity) ?? severity.ToString();
    }

    public static string GetCategory(DiagnosticCategory category)
    {
        return AppResources.TryGetString("DiagnosticCategory_" + category) ?? category.ToString();
    }
}