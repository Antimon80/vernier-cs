using App.Models;

namespace App.Views;

public partial class KeepSeriesDialog : ContentPage
{
    private readonly TaskCompletionSource<KeepSeriesChoice> _result = new();

    /// <summary>
    /// Asks whether the last, still unconfirmed measurement should be kept or discarded before a new measurement starts.
    /// </summary>
    /// <param name="series"></param>
    public KeepSeriesDialog(MeasurementSeries series)
    {
        InitializeComponent();
        BindingContext = series;
    }

    /// <summary>
    /// Completes with the user's choice as soon as a button is clicked.
    /// </summary>
    public Task<KeepSeriesChoice> Result => _result.Task;

    private async void KeepClicked(object? sender, EventArgs e) => await Close(KeepSeriesChoice.Keep);
    private async void DiscardClicked(object? sender, EventArgs e) => await Close(KeepSeriesChoice.Discard);
    private async void CancelClicked(object? sender, EventArgs e) => await Close(KeepSeriesChoice.Cancel);

    private async Task Close(KeepSeriesChoice choice)
    {
        if (!_result.TrySetResult(choice))
        {
            return;
        }

        await Navigation.PopModalAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        _result.TrySetResult(KeepSeriesChoice.Cancel);
    }
}