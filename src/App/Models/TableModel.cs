using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace App.Models;

/// <summary>
/// Represents a cell in the wide measurement table.
/// </summary>
public sealed partial class TableCell : ObservableObject
{
    [ObservableProperty]
    public partial string? Value { get; set; }

    public Color Color { get; init; } = Colors.Black;
}

/// <summary>
/// Represents a row in the wide measurement table.
/// </summary>
public sealed class WideTableRow
{
    public ObservableCollection<TableCell> Cells { get; } = [];
}

/// <summary>
/// Defines the header and display color of a table column.
/// </summary>
public sealed record TableColumn(string Header, Color Color);


/// <summary>
/// Owns and maintains a device-agnostic wide-table representation: one live series plus a bounded
/// history of previously archived series, each contributing an x/y pair of columns.
///
/// This class only knows how to lay out columns, rows and cells. It has no notion of what a device
/// measures, which acquisition mode is active, or what the header text should say - callers decide
/// that and pass it in via <see cref="SetLiveHeaders"/>.
/// </summary>
public sealed partial class WideMeasurementTable : ObservableObject
{
    private readonly MeasurementDataSet _data;
    private MeasurementSeries? _subscribedLive;

    /// <summary>
    /// Creates a wide measurement table for the specified data set and subscribes to its changes.
    /// </summary>
    public WideMeasurementTable(MeasurementDataSet data)
    {
        _data = data ?? throw new ArgumentNullException(nameof(data));

        _data.Series.CollectionChanged += OnSeriesCollectionChanged;
        _data.PropertyChanged += OnDataPropertyChanged;

        SubscribeToLive();
        RebuildColumns();
    }

    /// <summary>
    /// Gets the column definitions displayed by the wide table.
    /// </summary>
    public ObservableCollection<TableColumn> Columns { get; } = [];

    /// <summary>
    /// Gets the rows containing the live series and all retained archived series.
    /// </summary>
    public ObservableCollection<WideTableRow> WideRows { get; } = [];

    /// <summary>
    /// Gets or sets the row currently selected (clicked) by the user in the wide measurement table.
    /// Bound two-way to the table's <c>SelectedItem</c> so a click both marks the row visually and
    /// makes the selected wavelength/value pair available to the view model.
    /// </summary>
    [ObservableProperty]
    public partial WideTableRow? SelectedWideRow { get; set; }

    /// <summary>
    /// Ensures that the wide table contains at least the requested number of rows and initializes
    /// each new row with one cell per current column.
    /// </summary>
    public void EnsureRowCount(int minimumCount)
    {
        while (WideRows.Count < minimumCount)
        {
            WideTableRow row = new();

            for (int i = 0; i < Columns.Count; i++)
            {
                row.Cells.Add(new TableCell { Color = Columns[i].Color });
            }

            WideRows.Add(row);
        }
    }

    /// <summary>
    /// Returns the series in display order: the live series first (leftmost), then the frozen
    /// series, newest first. Series number i occupies columns 2*i (x) and 2*i+1 (y).
    /// </summary>
    private List<MeasurementSeries> GetDisplayedSeries()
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

        return displayed;
    }

    /// <summary>
    /// Rebuilds the column structure and table rows for the currently displayed series.
    /// Existing selection and rows are cleared before the series data is written.
    /// </summary>
    private void RebuildColumns()
    {
        List<MeasurementSeries> displayed = GetDisplayedSeries();

        Columns.Clear();

        foreach (MeasurementSeries series in displayed)
        {
            Columns.Add(new TableColumn(series.XAxis.Header, Colors.Black));
            Columns.Add(new TableColumn(series.YAxis.Header, series.Color));
        }

        SelectedWideRow = null;
        WideRows.Clear();

        for (int i = 0; i < displayed.Count; i++)
        {
            WriteSeriesCells(i, displayed[i]);
        }
    }

    /// <summary>
    /// Writes the data points of a series into its assigned pair of columns.
    /// </summary>
    private void WriteSeriesCells(int seriesIndex, MeasurementSeries series)
    {
        int xColumn = 2 * seriesIndex;
        int yColumn = xColumn + 1;

        EnsureRowCount(series.Count);

        for (int row = 0; row < WideRows.Count; row++)
        {
            ObservableCollection<TableCell> cells = WideRows[row].Cells;

            if (row < series.Count)
            {
                cells[xColumn].Value = series.XAxis.FormatValue(series.XValues[row]);
                cells[yColumn].Value = series.YAxis.FormatValue(series.YValues[row]);
            }
            else
            {
                cells[xColumn].Value = null;
                cells[yColumn].Value = null;
            }
        }
    }

    /// <summary>
    /// Rebuilds the table when the collection of archived series changes.
    /// </summary>
    private void OnSeriesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RebuildColumns();
    }

    /// <summary>
    /// Updates the live-series subscription and rebuilds the table when the live series changes.
    /// </summary>
    private void OnDataPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(MeasurementDataSet.Live))
        {
            return;
        }

        SubscribeToLive();
        RebuildColumns();
    }

    /// <summary>
    /// Updates the table cells when new data is added to the live series.
    /// </summary>
    private void OnLiveDataChanged(object? sender, EventArgs e)
    {
        if (_data.Live is null)
        {
            return;
        }

        WriteSeriesCells(0, _data.Live);
    }

    /// <summary>
    /// Updates the subscription to the current live series.
    /// </summary>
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
