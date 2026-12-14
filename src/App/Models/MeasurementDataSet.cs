using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace App.Models;

/// <summary>
/// Manages the collection of measurement series, including the active live series.
/// </summary>
public sealed partial class MeasurementDataSet : ObservableObject
{
    /// <summary>
    /// Available colors for measurement series.
    /// </summary>
    private static readonly Color[] Palette = [
        Color.FromArgb("#C62828"),
        Color.FromArgb("#2E7D32"),
        Color.FromArgb("#1565C0"),
        Color.FromArgb("#E65100"),
        Color.FromArgb("#6A1B9A"),
        Color.FromArgb("#00838F"),
        Color.FromArgb("#AD1457"),
        Color.FromArgb("#4E342E"),
        Color.FromArgb("#283593"),
        Color.FromArgb("#558B2F"),
        Color.FromArgb("#37474F")
    ];

    /// <summary>
    /// Gets or sets the currently active live measurement series.
    /// </summary>
    [ObservableProperty]
    public partial MeasurementSeries? Live { get; set; }

    /// <summary>
    /// Maximum number of frozen series kept at the same time.
    /// </summary>
    public const int MaximumSeriesCount = 10;

    /// <summary>
    /// Gets the collection of completed measurement series.
    /// </summary>
    public ObservableCollection<MeasurementSeries> Series { get; } = [];

    public MeasurementSeries? UnconfirmedSeries => Series.LastOrDefault(series => !series.IsConfirmed);

    /// <summary>
    /// Creates a new live measurement series with a unique name and an available color.
    /// </summary>
    public void StartLive(string namePrefix, SeriesAxis x, SeriesAxis y, SeriesStyle style)
    {
        Live = new MeasurementSeries(Guid.NewGuid(), DateTimeOffset.UtcNow, x, y,
            style, NextName(namePrefix), NextFreeColor());
    }

    /// <summary>
    /// Freezes the current live series and adds it to the completed series collection.
    /// Empty live series are discarded.
    /// </summary>
    public void FreezeLive()
    {
        if (Live is null)
        {
            return;
        }

        if (Live.Count == 0)
        {
            Live = null;
            return;
        }

        MeasurementSeries frozen = Live;

        frozen.Freeze();
        Series.Add(frozen);

        Live = null;
    }

    /// <summary>
    /// Removes a frozen series. Its color and number become available again.
    /// </summary>
    /// <param name="series"></param>
    public void Remove(MeasurementSeries series)
    {
        Series.Remove(series);
    }

    /// <summary>
    /// Adds series loaded from a file. A series keeps its saved color if it is still free,
    /// otherwise it gets the next free one.
    /// </summary>
    public void AddLoaded(IEnumerable<MeasurementSeries> loaded)
    {
        foreach (MeasurementSeries series in loaded)
        {
            if (Series.Any(existing => existing.Color == series.Color))
            {
                series.Color = NextFreeColor();
            }

            Series.Add(series);
        }
    }

    /// <summary>
    /// Returns the next available color that is not assigned to an existing or live series.
    /// </summary>
    private Color NextFreeColor()
    {
        foreach (Color color in Palette)
        {
            bool usedBySeries = Series.Any(series => series.Color == color);
            bool usedByLive = Live is not null && Live.Color == color;

            if (!usedBySeries && !usedByLive)
            {
                return color;
            }
        }

        throw new InvalidOperationException("No free color is available for another measurement series.");
    }

    /// <summary>
    /// Generates the next sequential name for a series with the specified prefix.
    /// </summary>
    private string NextName(string prefix)
    {
        int maximum = 0;
        string namePrefix = $"{prefix}_";

        foreach (MeasurementSeries series in Series)
        {
            if (series.Name.StartsWith(namePrefix, StringComparison.Ordinal)
                && int.TryParse(series.Name[namePrefix.Length..], out int number))
            {
                maximum = Math.Max(maximum, number);
            }
        }

        if (Live is not null && Live.Name.StartsWith(namePrefix, StringComparison.Ordinal)
            && int.TryParse(Live.Name[namePrefix.Length..], out int liveNumber))
        {
            maximum = Math.Max(maximum, liveNumber);
        }

        return $"{prefix}_{maximum + 1}";
    }
}