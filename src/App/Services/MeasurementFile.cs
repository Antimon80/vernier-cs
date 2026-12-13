using System.Text.Json;
using System.Text.Json.Serialization;
using App.Models;

namespace App.Services;

/// <summary>
/// Reads and writes the app's own measurement file format (.mwk): JSON with a format version,
/// containing complete series including their metadata.
///
/// The file uses its own data classes (below) instead of <see cref="MeasurementSeries"/>, so the
/// model can change without breaking existing files.
/// </summary>
public static class MeasurementFile
{
    public const string Extension = ".mwk";

    /// <summary>
    /// Increase when the structure changes, and keep reading older versions.
    /// </summary>
    public const int CurrentFormatVersion = 1;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
        Converters = { new JsonStringEnumConverter() }
    };

    /// <summary>
    /// Writes the given series to the stream.
    /// </summary>
    public static async Task Write(Stream stream, IEnumerable<MeasurementSeries> series, CancellationToken ct = default)
    {
        MeasurementFileData file = new(
            CurrentFormatVersion,
            AppInfo.Current.Name,
            DateTimeOffset.Now,
            [.. series.Select(ToData)]
        );

        await JsonSerializer.SerializeAsync(stream, file, Options, ct);
    }

    /// <summary>
    /// Reads all series from the stream. They are returned frozen and confirmed, ready to be added.
    /// </summary>
    /// <exception cref="InvalidDataException">The file is not a valid measurement file.</exception>
    public static async Task<IReadOnlyList<MeasurementSeries>> Read(Stream stream, CancellationToken ct = default)
    {
        MeasurementFileData? file = await JsonSerializer.DeserializeAsync<MeasurementFileData>(stream, Options, ct);

        if (file?.Series is null)
        {
            throw new InvalidDataException("The file contains no measurment data.");
        }

        if (file.FormatVersion > CurrentFormatVersion)
        {
            throw new InvalidDataException($"The file has format version {file.FormatVersion}, but only up to {CurrentFormatVersion} is supported.");
        }

        if (file.Series.Count > MeasurementDataSet.MaximumSeriesCount)
        {
            throw new InvalidDataException($"The file contains more than {MeasurementDataSet.MaximumSeriesCount} series.");
        }

        return [.. file.Series.Select(FromData)];
    }

    private static SeriesData ToData(MeasurementSeries series)
    {
        return new SeriesData(
            series.Id,
            series.RecordedAt,
            series.Name,
            series.Color.ToArgbHex(),
            series.IsVisible,
            series.Style,
            ToData(series.XAxis),
            ToData(series.YAxis),
            new Dictionary<string, string>(series.Metadata),
            [.. series.XValues],
            [.. series.YValues]
        );
    }

    private static AxisData ToData(SeriesAxis axis)
    {
        return new AxisData(axis.Title, axis.Unit, axis.Format);
    }

    private static MeasurementSeries FromData(SeriesData data)
    {
        if (data.X is null || data.Y is null || data.X.Length != data.Y.Length)
        {
            throw new InvalidDataException($"The series '{data.Name}' has inconsistent values.");
        }

        MeasurementSeries series = new(
            data.Id,
            data.RecordedAt,
            FromData(data.XAxis),
            FromData(data.YAxis),
            data.Style,
            data.Name,
            Color.FromArgb(data.Color),
            data.Metadata
        );

        series.ReplaceAll(data.X, data.Y);
        series.Freeze();

        series.IsVisible = data.IsVisible;
        series.IsConfirmed = true;

        return series;
    }

    private static SeriesAxis FromData(AxisData axis)
    {
        return new SeriesAxis(axis.Title, axis.Unit, axis.Format);
    }

    // Data classes of the file format. Their property names become the JSON field names.

    internal sealed record MeasurementFileData(
        int FormatVersion,
        string Application,
        DateTimeOffset SavedAt,
        List<SeriesData> Series
    );

    internal sealed record SeriesData(
        Guid Id,
        DateTimeOffset RecordedAt,
        string Name,
        string Color,
        bool IsVisible,
        SeriesStyle Style,
        AxisData XAxis,
        AxisData YAxis,
        Dictionary<string, string> Metadata,
        double[] X,
        double[] Y
    );

    internal sealed record AxisData(string Title, string Unit, string Format);
}