using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Drawing;

namespace App.Models;

public sealed partial class ChartModel : ObservableObject
{
    private readonly MeasurementDataSet _data;
    private MeasurementSeries? _subscribedLive;

    public ChartModel(MeasurementDataSet data)
    {
        _data = data ?? throw new ArgumentNullException(nameof(data));

        _data.Series.CollectionChanged += OnSeriesCollectionChanged;
        _data.PropertyChanged += OnDataPropertyChanged;

        SubscribeToLive();
        RefreshDisplayedSeries();
    }

    /// <summary>
    /// Gets the axes of the current mode. Only series with the same axes are displayed.
    /// </summary>
    public SeriesAxis? XAxis { get; private set; }
    public SeriesAxis? YAxis { get; private set; }

    /// <summary>
    /// Gets the series to draw, in drawing order: the live series comes last and is drawn on top.
    /// Every change creates a new list, which tells the view to redraw.
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<MeasurementSeries> DisplayedSeries { get; private set; } = [];

    [ObservableProperty]
    public partial string ChartTitle { get; set; } = "";

    [ObservableProperty]
    public partial string XAxisTitle { get; set; } = "";

    [ObservableProperty]
    public partial string YAxisTitle { get; set; } = "";

    /// <summary>
    /// Gets or sets whether the wavelength color strip is displayed below the chart.
    /// Only meaningful when the x-axis shows wavelength in nm.
    /// </summary>
    [ObservableProperty]
    public partial bool ShowSpectrumStrip { get; set; }

    /// <summary>
    /// Gets or sets whether the x-axis grows automatically when the live series runs past its right edge.
    /// </summary>
    [ObservableProperty]
    public partial bool FollowLiveX { get; set; }

    [ObservableProperty]
    public partial double XMinimum { get; set; } = 0;

    [ObservableProperty]
    public partial double XMaximum { get; set; } = 1;

    [ObservableProperty]
    public partial double YMinimum { get; set; } = 0;

    [ObservableProperty]
    public partial double YMaximum { get; set; } = 1;

    /// <summary>
    /// Gets or sets the lowest value the user may enter for the x-axis range fields.
    /// <see langword="null"/> leaves the x-axis unbounded on that side.
    /// </summary>
    [ObservableProperty]
    public partial double? XAxisLowerLimit { get; set; }

    /// <summary>
    /// Gets or sets the highest value the user may enter for the x-axis range fields.
    /// See <see cref="XAxisLowerLimit"/>.
    /// </summary>
    [ObservableProperty]
    public partial double? XAxisUpperLimit { get; set; }

    /// <summary>
    /// Gets or sets the lowest value the user may enter for the y-axis range fields.
    /// See <see cref="XAxisLowerLimit"/>.
    /// </summary>
    [ObservableProperty]
    public partial double? YAxisLowerLimit { get; set; }

    /// <summary>
    /// Gets or sets the highest value the user may enter for the y-axis range fields.
    /// See <see cref="XAxisLowerLimit"/>.
    /// </summary>
    [ObservableProperty]
    public partial double? YAxisUpperLimit { get; set; }

    /// <summary>
    /// Scales both axes so that all displayed series are fully visible.
    /// </summary>
    public void AutoscaleFull()
    {
        List<(double X, double Y)> points = [.. GetDisplayedPoints()];

        if (points.Count == 0)
        {
            return;
        }

        (XMinimum, XMaximum) = ClampToLimits(GetRangeWithPadding([.. points.Select(point => point.X)]), XAxisLowerLimit, XAxisUpperLimit);
        (YMinimum, YMaximum) = ClampToLimits(GetRangeWithPadding([.. points.Select(point => point.Y)]), YAxisLowerLimit, YAxisUpperLimit);
    }

    /// <summary>
    /// Scales the y-axis to the displayed points inside the current x-range.
    /// </summary>
    public void AutoscaleYAxis()
    {
        List<double> visibleY = [.. GetDisplayedPoints().Where(point => point.X >= XMinimum && point.X <= XMaximum).Select(point => point.Y)];

        if (visibleY.Count == 0)
        {
            return;
        }

        (YMinimum, YMaximum) = ClampToLimits(GetRangeWithPadding(visibleY), XAxisLowerLimit, XAxisUpperLimit);
    }

    public void SetAxes(SeriesAxis xAxis, SeriesAxis yAxis)
    {
        XAxis = xAxis;
        YAxis = yAxis;

        RefreshDisplayedSeries();
    }

    /// <summary>
    /// Shows series that were recorded in a different mode, e.g. from a file: takes over their axes,
    /// derives the titles from them and scales to the data. The device restores its own chart
    /// configuration when its mode changes or a measurement starts.
    /// </summary>
    public void ShowAxesOf(MeasurementSeries series, string title)
    {
        SetAxes(series.XAxis, series.YAxis);

        ChartTitle = title;
        XAxisTitle = series.XAxis.Header;
        YAxisTitle = series.YAxis.Header;

        XAxisLowerLimit = null;
        XAxisUpperLimit = null;
        YAxisLowerLimit = null;
        YAxisUpperLimit = null;

        ShowSpectrumStrip = series.XAxis.Unit == "nm";
        FollowLiveX = false;

        AutoscaleFull();
    }

    private static (double Minimum, double Maximum) GetRangeWithPadding(IReadOnlyList<double> values, double paddingFraction = 0.05)
    {
        double min = values.Min();
        double max = values.Max();
        double range = max - min;

        if (range <= 0)
        {
            double fallback = min != 0 ? Math.Abs(min) * 0.1 : 1;
            return (min - fallback, max + fallback);
        }

        double padding = range * paddingFraction;
        return (min - padding, max + padding);
    }

    /// <summary>
    /// Returns all points of the displayed series. Invalid values (NaN, infinity) are skipped.
    /// </summary>
    private IEnumerable<(double X, double Y)> GetDisplayedPoints()
    {
        foreach (MeasurementSeries series in DisplayedSeries)
        {
            for (int i = 0; i < series.Count; i++)
            {
                double x = series.XValues[i];
                double y = series.YValues[i];

                if (double.IsFinite(x) && double.IsFinite(y))
                {
                    yield return (x, y);
                }
            }
        }
    }

    /// <summary>
    /// Keeps an autoscaled range inside the axis limits, e. g. the wavelength of the sensor.
    /// </summary>
    private static (double Minimum, double Maximum) ClampToLimits((double Minimum, double Maximum) range, double? lower, double? upper)
    {
        double minimum = lower.HasValue ? Math.Max(range.Minimum, lower.Value) : range.Minimum;
        double maximum = upper.HasValue ? Math.Min(range.Maximum, upper.Value) : range.Maximum;

        return minimum < maximum ? (minimum, maximum) : range;
    }

    private void RefreshDisplayedSeries()
    {
        List<MeasurementSeries> displayed = [.. _data.Series.Where(IsDisplayable)];

        if (_data.Live is not null && !_data.Series.Contains(_data.Live) && IsDisplayable(_data.Live))
        {
            displayed.Add(_data.Live);
        }

        DisplayedSeries = displayed;

    }

    private bool IsDisplayable(MeasurementSeries series)
    {
        return series.IsVisible && series.XAxis == XAxis && series.YAxis == YAxis;
    }

    private void OnSeriesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems is not null)
        {
            foreach (MeasurementSeries series in e.OldItems)
            {
                series.PropertyChanged -= OnSeriesPropertyChanged;
            }
        }

        if (e.NewItems is not null)
        {
            foreach (MeasurementSeries series in e.NewItems)
            {
                series.PropertyChanged += OnSeriesPropertyChanged;
            }
        }

        RefreshDisplayedSeries();
    }

    private void OnSeriesPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MeasurementSeries.IsVisible))
        {
            RefreshDisplayedSeries();
        }
    }

    private void OnDataPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(MeasurementDataSet.Live))
        {
            return;
        }

        SubscribeToLive();
        RefreshDisplayedSeries();
    }

    private void OnLiveDataChanged(object? sender, EventArgs e)
    {
        RefreshDisplayedSeries();
        ExtendXAxisToLatestPoint();
    }

    /// <summary>
    /// Extends the x-axis by half its current range when the newest live point lies beyond the right edge.
    /// </summary>
    private void ExtendXAxisToLatestPoint()
    {
        if (!FollowLiveX || _data.Live is not { Count: > 0 } live || !IsDisplayable(live))
        {
            return;
        }

        double latestX = live.XValues[live.Count - 1];

        if (!double.IsFinite(latestX) || latestX <= XMaximum)
        {
            return;
        }

        double range = XMaximum - XMinimum;
        XMaximum = Math.Max(latestX, XMaximum + range / 2);
    }

    private void SubscribeToLive()
    {
        if (_subscribedLive is not null)
        {
            _subscribedLive.DataChanged -= OnLiveDataChanged;
        }

        _subscribedLive = _data.Live;

        if (_subscribedLive is not null)
        {
            _subscribedLive.DataChanged += OnLiveDataChanged;
        }
    }
}