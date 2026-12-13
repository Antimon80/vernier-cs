using System.Runtime.CompilerServices;
using System.Text;
using App.Resources.Strings;
using App.Services;
using App.Views;
using Backend.Util;

namespace App.Util;

public static class ViewModelHelpers
{
    /// <summary>
    /// Shows an error to the user and records it in the diagnostics and the log file.
    /// Use for problems that directly follow a user action (opening, saving, changing a mode).
    /// </summary>
    /// <param name="message">Understandable text for the user.</param>
    /// <param name="exception">Cause; shown as expandable details and written to the log in full.</param>
    /// <param name="code">Diagnostic code, e.g. "APP.FILE.OPEN_FAILED".</param>
    public static async Task ShowErrorAsync(string message, Exception? exception = null,
        string code = "APP.ERROR", DiagnosticCategory category = DiagnosticCategory.Unexpected,
        [CallerMemberName] string source = "")
    {
        DiagnosticsService? diagnostics = IPlatformApplication.Current?.Services.GetService<DiagnosticsService>();

        diagnostics?.Report(
            new DiagnosticEntry(code, DiagnosticSeverity.Error, category, message, exception?.Message, Source: source),
            exception);

        string? details = exception is null ? null : DescribeException(exception, diagnostics?.LogDirectory);

        await ShowDialogAsync(AppResources.Dialog_ErrorTitle, message, details);
    }

    /// <summary>
    /// Shows an exception whose message is already meant for the user.
    /// </summary>
    public static Task ShowErrorAsync(Exception exception, [CallerMemberName] string source = "")
    {
        return ShowErrorAsync(exception.Message, exception, source: source);
    }

    /// <summary>
    /// Shows a notice that is not an error, e.g. why an action is currently not possible.
    /// </summary>
    public static Task ShowMessageAsync(string title, string message)
    {
        return ShowDialogAsync(title, message, null);
    }

    public static Task ShowNotImplementedAsync(string feature)
    {
        return ShowDialogAsync(feature, "not implemented yet", null);
    }

    public static Page? GetCurrentPage()
    {
        Page? root = Application.Current?.Windows.FirstOrDefault()?.Page;

        if (root is null)
        {
            return null;
        }

        IReadOnlyList<Page>? modalStack = root.Navigation?.ModalStack;

        return modalStack is { Count: > 0 } ? modalStack[^1] : root;
    }

    private static async Task ShowDialogAsync(string title, string message, string? details)
    {
        Page? page = GetCurrentPage();

        if (page is null)
        {
            return;
        }

        MessageDialog dialog = new(title, message, details);
        await page.Navigation.PushModalAsync(dialog);
        await dialog.Closed;
    }

    /// <summary>
    /// Lists the exception and all its inner exceptions, one line each, plus where to find the log.
    /// The full stack trace is only in the log file.
    /// </summary>
    private static string DescribeException(Exception exception, string? logDirectory)
    {
        StringBuilder text = new();

        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            text.AppendLine($"{current.GetType().Name}: {current.Message}");
        }

        if (logDirectory is not null)
        {
            text.AppendLine();
            text.Append(string.Format(AppResources.Dialog_LogHint, logDirectory));
        }

        return text.ToString();
    }
}