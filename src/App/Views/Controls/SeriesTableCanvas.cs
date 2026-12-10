using App.Models;
using SkiaSharp;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;

namespace App.Views.Controls;

/// <summary>
/// Draws the visible part of the measurement table: a fixed header row plus only the rows and
/// columns inside the current scroll window. Each series occupies two columns (x and y).
///
/// Internal rendering engine of <see cref="SeriesTable"/>, which supplies the scroll position.
/// Nothing is created per cell, so memory use does not depend on the number of rows or series.
/// </summary>
public sealed class SeriesTableCanvas : SKCanvasView
{
    internal const float HeaderHeight = 28f;
    internal const float RowHeight = 24f;
    internal const float ColumnWidth = 120f;

    private const float CellPadding = 8f;
    private const float FontSize = 14f;

    private static readonly SKColor BackgroundColor = new(0xEE, 0xEE, 0xEE);
    private static readonly SKColor HeaderColor = new(0xDD, 0xDD, 0xDD);

    private IReadOnlyList<MeasurementSeries> _series = [];
    private double _scrollX;
    private double _scrollY;

    public IReadOnlyList<MeasurementSeries> Series
    {
        get => _series;
        set { _series = value; InvalidateSurface(); }
    }

    public double ScrollX
    {
        get => _scrollX;
        set { _scrollX = value; InvalidateSurface(); }
    }

    public double ScrollY
    {
        get => _scrollY;
        set { _scrollY = value; InvalidateSurface(); }
    }

    protected override void OnPaintSurface(SKPaintSurfaceEventArgs e)
    {
        SKCanvas canvas = e.Surface.Canvas;
        canvas.Clear(BackgroundColor);

        if (Width <= 0 || Height <= 0)
        {
            base.OnPaintSurface(e);
            return;
        }

        float scale = e.Info.Width / (float)Width;
        float viewWidth = (float)Width;
        float viewHeight = (float)Height;
        float scrollX = (float)_scrollX;
        float scrollY = (float)_scrollY;

        canvas.Save();
        canvas.Scale(scale);

        using SKFont font = new() { Size = FontSize };
        using SKFont headerFont = new(SKTypeface.FromFamilyName(null, SKFontStyle.Bold), FontSize);
        using SKPaint paint = new() { IsAntialias = true };

        int rowCount = Series.Count == 0 ? 0 : Series.Max(series => series.Count);
        int firstRow = Math.Max(0, (int)(scrollY / RowHeight));
        int lastRow = Math.Min(rowCount - 1, (int)((scrollY + viewHeight - HeaderHeight) / RowHeight));

        canvas.Save();
        canvas.ClipRect(new SKRect(0, HeaderHeight, viewWidth, viewHeight));

        for (int row = firstRow; row <= lastRow; row++)
        {
            float baseline = HeaderHeight + (row + 1) * RowHeight - scrollY - 7f;

            for (int i = 0; i < Series.Count; i++)
            {
                MeasurementSeries series = Series[i];
                float left = 2 * i * ColumnWidth - scrollX;

                if (left + 2 * ColumnWidth < 0 || left > viewWidth || row >= series.Count)
                {
                    continue;
                }

                paint.Color = SKColors.Black;
                canvas.DrawText(series.XAxis.FormatValue(series.XValues[row]),
                    left + ColumnWidth - CellPadding, baseline, SKTextAlign.Right, font, paint);

                paint.Color = series.Color.ToSKColor();
                canvas.DrawText(series.YAxis.FormatValue(series.YValues[row]),
                    left + 2 * ColumnWidth - CellPadding, baseline, SKTextAlign.Right, font, paint);
            }
        }

        canvas.Restore();

        paint.Color = HeaderColor;
        canvas.DrawRect(0, 0, viewWidth, HeaderHeight, paint);

        float headerBaseline = HeaderHeight - 8f;

        for (int i = 0; i < Series.Count; i++)
        {
            MeasurementSeries series = Series[i];
            float left = 2 * i * ColumnWidth - scrollX;

            paint.Color = SKColors.Black;
            canvas.DrawText(series.XAxis.Header, left + ColumnWidth / 2, headerBaseline,
                SKTextAlign.Center, headerFont, paint);

            paint.Color = series.Color.ToSKColor();
            canvas.DrawText(series.YAxis.Header, left + 1.5f * ColumnWidth, headerBaseline,
                SKTextAlign.Center, headerFont, paint);
        }

        canvas.Restore();
        base.OnPaintSurface(e);
    }
}