using System.Globalization;
using System.Text;
using App.Models;

namespace App.Services;

/// <summary>
/// Writes series as a CSV file for Excel: two header rows (name, axis titles), then the values of
/// all series side by side, like the table. Shorter series and invalid values leave empty cells.
/// </summary>
public static class CsvExport
{
    public const string Extension = ".csv";

    /// <summary>
    /// Writes the series using the separator and number format of the given culture, so Excel on a
    /// computer with that culture opens the file correctly by double-click.
    /// </summary>
    public static async Task Write(Stream stream, IReadOnlyList<MeasurementSeries> series, CultureInfo culture, CancellationToken ct = default)
    {
        string separator = culture.TextInfo.ListSeparator;

        await using StreamWriter writer = new(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true), leaveOpen: true);

        await writer.WriteLineAsync(string.Join(separator,
            series.SelectMany(item => new[] { Escape(item.Name, separator), string.Empty })));

        await writer.WriteLineAsync(string.Join(separator,
            series.SelectMany(item => new[] { Escape(item.XAxis.Header, separator), Escape(item.YAxis.Header, separator) })));

        int rowCount = series.Count == 0 ? 0 : series.Max(item => item.Count);

        for (int row = 0; row < rowCount; row++)
        {
            ct.ThrowIfCancellationRequested();

            IEnumerable<string> cells = series.SelectMany(item => row < item.Count
                ? new[] { FormatValue(item.XValues[row], culture), FormatValue(item.YValues[row], culture) }
                : [string.Empty, string.Empty]);

            await writer.WriteLineAsync(string.Join(separator, cells));
        }
    }

    /// <summary>
    /// Full precision; NaN and infinity become empty cells, which Excel ignores in charts.
    /// </summary>
    private static string FormatValue(double value, CultureInfo culture)
    {
        return double.IsFinite(value) ? value.ToString(culture) : string.Empty;
    }

    /// <summary>
    /// Puts text in quotes if it contains the separator, a quote or a line break, as CSV requires.
    /// </summary>
    private static string Escape(string text, string separator)
    {
        bool needQuotes = text.Contains(separator) || text.Contains('"') || text.Contains('\n');

        return needQuotes ? $"\"{text.Replace("\"", "\"\"")}\"" : text;
    }
}