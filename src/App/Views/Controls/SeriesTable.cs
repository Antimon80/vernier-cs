using App.Models;

namespace App.Views.Controls;

/// <summary>
/// Scrollable measurement table. A transparent <see cref="ScrollView"/> scrolls an empty spacer of
/// the table's full size, which gives native scrolling (mouse wheel, scroll bars). Behind it,
/// <see cref="SeriesTableCanvas"/> draws exactly the part at the current scroll position.
/// </summary>
public sealed class SeriesTable : ContentView
{
    public static readonly BindableProperty SeriesProperty = BindableProperty.Create(
        nameof(Series), typeof(IReadOnlyList<MeasurementSeries>), typeof(SeriesTable), Array.Empty<MeasurementSeries>(),
        propertyChanged: (bindable, _, newValue) => ((SeriesTable)bindable).OnSeriesChanged((IReadOnlyList<MeasurementSeries>)newValue));

    private readonly SeriesTableCanvas _canvas = new();

    private readonly BoxView _spacer = new()
    {
        Color = Colors.Transparent,
        HorizontalOptions = LayoutOptions.Start,
        VerticalOptions = LayoutOptions.Start
    };

    public SeriesTable()
    {
        ScrollView scrollView = new()
        {
            Orientation = ScrollOrientation.Both,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Always,
            VerticalScrollBarVisibility = ScrollBarVisibility.Always,
            Content = _spacer
        };

        scrollView.Scrolled += (_, e) =>
        {
            _canvas.ScrollX = e.ScrollX;
            _canvas.ScrollY = e.ScrollY;
        };

        Grid root = new();
        root.Children.Add(_canvas);
        root.Children.Add(scrollView);

        Content = new Border
        {
            Stroke = Colors.Black,
            StrokeThickness = 1,
            Content = root
        };
    }

    public IReadOnlyList<MeasurementSeries> Series
    {
        get => (IReadOnlyList<MeasurementSeries>)GetValue(SeriesProperty);
        set => SetValue(SeriesProperty, value);
    }

    private void OnSeriesChanged(IReadOnlyList<MeasurementSeries> series)
    {
        _canvas.Series = series;

        int rowCount = series.Count == 0 ? 0 : series.Max(item => item.Count);

        _spacer.WidthRequest = 2 * series.Count * SeriesTableCanvas.ColumnWidth;
        _spacer.HeightRequest = SeriesTableCanvas.HeaderHeight + rowCount * SeriesTableCanvas.RowHeight;
    }
}