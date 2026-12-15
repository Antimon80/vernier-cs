using App.Resources.Strings;
using Backend.Diagnostics;

namespace App.Services;

/// <summary>
/// Last line of defence for exceptions that no code caught. Everything is written to the log file;
/// exceptions on the UI thread are additionally shown to the user, and the app keeps running.
/// </summary>
public static class UnhandledExceptionHandler
{
    /// <summary>
    /// Prevents a flood of dialogs if the same error repeats, e.g. in a drawing routine.
    /// </summary>
    public static bool _isShowingDialog;

    public static void Install(LogFile logFile)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            logFile.Write("Critical", "Unhandled", "Unhandled exception; the app terminates.", e.ExceptionObject as Exception);
        };

        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            logFile.Write("Error", "UnobservedTask", "A background task failed without being awaited.", e.Exception);
            e.SetObserved();
        };
    }

    /// <summary>
    /// Handles an exception on the UI thread that the platform allows us to catch:
    /// shows it to the user and logs it. The app keeps running.
    /// </summary>
    public static void HandelUiException(Exception exception)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            if (_isShowingDialog)
            {
                IPlatformApplication.Current?.Services.GetService<DiagnosticsService>()?.ReportException("APP.UNHANDLED", DiagnosticCategory.Unexpected,
                    "Unhandled exception on the UI thread.", exception, source: "Unhandled");
                return;
            }

            _isShowingDialog = true;

            try
            {
                await UserMessages.ShowErrorAsync(AppResources.Error_Unexpected, exception, "APP.UNHANDLED", DiagnosticCategory.Unexpected, source: "Unhandled");
            }
            catch
            {
                // if even the dialog fails, the log entry is all we can do
            }
            finally
            {
                _isShowingDialog = false;
            }
        });
    }
}