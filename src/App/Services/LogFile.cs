using System.Text;

namespace App.Services;

public sealed class LogFile
{
    private const int KeepDays = 14;
    private readonly Lock _lock = new();
    private static readonly TimeSpan RepeatInterval = TimeSpan.FromMinutes(1);

    /// <summary>
    /// When each message was last written and how often it was suppressed since then.
    /// </summary>
    private readonly Dictionary<string, (DateTime LastWritten, int Suppressed)> _recent = [];

    /// <summary>
    /// Appends lines to a daily log file in %LOCALAPPDATA%\Vernier\Logs, so problems can be traced
    /// afterwards. Thread-safe and never throws: logging must not break the app.
    ///
    /// Identical messages in a row are written once, followed by a line with the repeat count,
    /// so a failing loop cannot flood the file.
    /// </summary>
    public LogFile()
    {
        LogDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Vernier", "Logs");

        try
        {
            Directory.CreateDirectory(LogDirectory);
            DeleteOldFiles();
        }
        catch
        {
            // without a log directory the app still works; Write() the simply does nothing
        }
    }

    /// <summary>
    /// Gets the folder containing the log files.
    /// </summary>
    public string LogDirectory { get; }

    private string CurrentPath => Path.Combine(LogDirectory, $"vernier-{DateTime.Now:yyyy-MM-dd}.log");

    /// <summary>
    /// Writes one entry. The exception, if any, is written in full including its stack trace.
    /// The same message is written at most once per minute; repeats are counted instead.
    /// </summary>
    public void Write(string level, string source, string message, Exception? exception = null)
    {
        string key = $"{level}|{source}|{message}|{exception?.GetType().FullName}";
        DateTime now = DateTime.Now;

        lock (_lock)
        {
            try
            {
                StringBuilder text = new();

                AppendExpiredRepeats(text, now);

                if (_recent.TryGetValue(key, out var recent) && now - recent.LastWritten < RepeatInterval)
                {
                    _recent[key] = (recent.LastWritten, recent.Suppressed + 1);
                }
                else
                {
                    text.AppendLine($"{Timestamp(now)} [{level}] {source}: {message}");

                    if (exception is not null)
                    {
                        text.AppendLine(exception.ToString());
                    }

                    _recent[key] = (now, 0);
                }

                if (text.Length > 0)
                {
                    File.AppendAllText(CurrentPath, text.ToString());
                }
            }
            catch
            {
                // Never let logging break the app.
            }
        }
    }

    private void AppendExpiredRepeats(StringBuilder text, DateTime now)
    {
        foreach (string key in _recent.Keys.ToList())
        {
            (DateTime lastWritten, int suppressed) = _recent[key];

            if (now - lastWritten < RepeatInterval)
            {
                continue;
            }

            if (suppressed > 0)
            {
                string[] parts = key.Split('|');
                text.AppendLine($"{Timestamp(now)} [{parts[0]}] {parts[1]}: repeated {suppressed} times since {lastWritten:HH:mm:ss}: {parts[2]}");
            }

            _recent.Remove(key);
        }
    }

    private static string Timestamp(DateTime time) => DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");

    private void DeleteOldFiles()
    {
        DateTime limit = DateTime.Now.AddDays(-KeepDays);

        foreach (string file in Directory.GetFiles(LogDirectory, "vernier-*.log"))
        {
            if (File.GetLastWriteTime(file) < limit)
            {
                File.Delete(file);
            }
        }
    }


}