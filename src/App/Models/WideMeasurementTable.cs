using System.Collections.Specialized;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace App.Models;

/// <summary>
/// Device-agnostic model of the measurement table: one x/y column pair per series, the live series
/// first, then the frozen series, newest first.
///
/// It only decides which series are shown and in which order. Formatting and drawing happen in the
/// view (<c>SeriesTable</c>), and only for the cells currently visible.
/// </summary>
public sealed partial class WideMeasurementTable : ObservableObject
{
    private readonly MeasurementDataSet _data;
    private MeasurementSeries? _subscribedLive;

    public WideMeasurementTable(MeasurementDataSet data)
    {
        _data = data ?? throw new ArgumentNullException(nameof(data));

        _data.Series.CollectionChanged += OnSeriesCollectionChanged;
        _data.PropertyChanged += OnDataPropertyChanged;

        SubscribeToLive();
        RefreshDisplayedSeries();
    }

    /// <summary>
    /// Gets the series in display order (live first, then newest first). A new list is assigned on
    /// every change, including new live values, which tells the view to redraw.
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<MeasurementSeries> DisplayedSeries { get; private set; } = [];

    private void RefreshDisplayedSeries()
    {
        List<MeasurementSeries> displayed = [];

        if (_data.Live is not null && !_data.Series.Contains(_data.Live))
        {
            displayed.Add(_data.Live);
        }

        for (int i = _data.Series.Count - 1; i >= 0; i--)
        {
            displayed.Add(_data.Series[i]);
        }

        DisplayedSeries = displayed;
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