using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace App.Models;

/// <summary>
/// Defines how a measurement series is displayed in the chart.
/// </summary>
public enum SeriesStyle
{
    Line,
    Points
}

/// <summary>
/// The user's answer when a new measurement is started while the last one is still unconfirmed.
/// </summary>
public enum KeepSeriesChoice
{
    Keep,
    Discard,
    Cancel
}

/// <summary>
/// Defines the title, unit and numeric format of a measurement axis.
/// </summary>
public sealed record SeriesAxis(string Title, string Unit, string Format)
{
    public string Header => string.IsNullOrEmpty(Unit) ? Title : $"{Title} [{Unit}]";

    public string FormatValue(double value) => value.ToString(Format, CultureInfo.CurrentCulture);
}

/// <summary>
/// Represents a measurement series with its data, display settings and metadata.
/// </summary>
public sealed partial class MeasurementSeries : ObservableObject
{
    private readonly List<double> _xValues = [];
    private readonly List<double> _yValues = [];

    /// <summary>
    /// Creates a measurement series with the specified axes, style and display properties.
    /// </summary>
    public MeasurementSeries(Guid id, DateTimeOffset recordedAt, SeriesAxis xAxis, SeriesAxis yAxis,
        SeriesStyle style, string name, Color color, Dictionary<string, string>? metadata = null)
    {
        Id = id;
        RecordedAt = recordedAt;
        XAxis = xAxis ?? throw new ArgumentNullException(nameof(xAxis));
        YAxis = yAxis ?? throw new ArgumentNullException(nameof(yAxis));
        Style = style;

        Name = name ?? throw new ArgumentNullException(nameof(name));
        Color = color ?? throw new ArgumentNullException(nameof(color));

        Metadata = metadata ?? [];
    }

    public Guid Id { get; }
    public DateTimeOffset RecordedAt { get; }

    public SeriesAxis XAxis { get; }
    public SeriesAxis YAxis { get; }

    public SeriesStyle Style { get; }

    [ObservableProperty]
    public partial string Name { get; set; } = string.Empty;

    [ObservableProperty]
    public partial Color Color { get; set; } = Colors.Blue;

    /// <summary>
    /// Gets or sets whether the series is displayed in the chart.
    /// </summary>
    [ObservableProperty]
    public partial bool IsVisible { get; set; } = true;

    /// <summary>
    /// Gets or sets whether the series has been confirmed by the user.
    /// </summary>
    [ObservableProperty]
    public partial bool IsConfirmed { get; set; }

    /// <summary>
    /// Gets whether the series is frozen and can no longer be modified.
    /// </summary>
    public bool IsFrozen { get; private set; }

    public Dictionary<string, string> Metadata { get; }

    public IReadOnlyList<double> XValues => _xValues;
    public IReadOnlyList<double> YValues => _yValues;

    public int Count => _xValues.Count;

    public event EventHandler? DataChanged;

    /// <summary>
    /// Appends a data point to the series.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The series is frozen.
    /// </exception>
    public void Append(double x, double y)
    {
        if (IsFrozen)
        {
            throw new InvalidOperationException("The measurement series is frozen.");
        }

        _xValues.Add(x);
        _yValues.Add(y);

        OnDataChanged();
    }

    /// <summary>
    /// Replaces all data points in the series.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The series is frozen.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// The X and Y collections contain different numbers of values.
    /// </exception>
    public void ReplaceAll(IReadOnlyList<double> x, IReadOnlyList<double> y)
    {
        if (IsFrozen)
        {
            throw new InvalidOperationException("The measurement series is frozen.");
        }

        if (x.Count != y.Count)
        {
            throw new ArgumentException("X and Y values must contain the same number of elements.");
        }

        _xValues.Clear();
        _yValues.Clear();

        _xValues.AddRange(x);
        _yValues.AddRange(y);

        OnDataChanged();
    }

    /// <summary>
    /// Freezes the series, preventing further changes to its measurement data.
    /// </summary>
    public void Freeze()
    {
        if (IsFrozen)
        {
            return;
        }

        IsFrozen = true;
        OnPropertyChanged(nameof(IsFrozen));
    }

    private void OnDataChanged()
    {
        OnPropertyChanged(nameof(XValues));
        OnPropertyChanged(nameof(YValues));
        OnPropertyChanged(nameof(Count));

        DataChanged?.Invoke(this, EventArgs.Empty);
    }
}