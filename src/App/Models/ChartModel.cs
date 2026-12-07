using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.Specialized;
using System.ComponentModel;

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

    [ObservableProperty]
    public partial double XMinimum { get; set; }

    [ObservableProperty]
    public partial double XMaximum { get; set; }

    [ObservableProperty]
    public partial double YMinimum { get; set; }

    [ObservableProperty]
    public partial double YMaximum { get; set; }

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

    [ObservableProperty]
    public partial IReadOnlyList<double> XValues { get; set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<double> YValues { get; set; } = [];

    public void AutoscaleFull()
    {
        if (XValues.Count == 0 || YValues.Count == 0)
        {
            return;
        }

        (XMinimum, XMaximum) = GetRangeWithPadding(XValues);
        (YMinimum, YMaximum) = GetRangeWithPadding(YValues);
    }

    public void AutoscaleYAxis()
    {
        List<double> visibleY = [];
        int count = Math.Min(XValues.Count, YValues.Count);

        for (int i = 0; i < count; i++)
        {
            double x = XValues[i];
            double y = YValues[i];

            if (x >= XMinimum && x <= XMaximum && double.IsFinite(y))
            {
                visibleY.Add(y);
            }
        }
        if (visibleY.Count == 0)
        {
            return;
        }

        (YMinimum, YMaximum) = GetRangeWithPadding(visibleY);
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

    public void SetAxes(SeriesAxis xAxis, SeriesAxis yAxis)
    {
        XAxis = xAxis;
        YAxis = yAxis;

        RefreshDisplayedSeries();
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
        RefreshDisplayedSeries();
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