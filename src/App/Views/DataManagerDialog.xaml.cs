using App.ViewModels;
using App.Models;
using App.Resources.Strings;

namespace App.Views;

public partial class DataManagerDialog : ContentPage
{
    private DataManagerViewModel ViewModel => (DataManagerViewModel)BindingContext;

    public DataManagerDialog(DataManagerViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;

        viewModel.DeleteConfirmationRequested += ConfirmDelete;
    }

    private async void OkClicked(object? sender, EventArgs e)
    {
        ViewModel.ApplyChanges();

        await Navigation.PopModalAsync();
    }

    private async void CancelClicked(object? sender, EventArgs e)
    {
        await Navigation.PopModalAsync();
    }

    private void NameEditingFinished(object? sender, EventArgs e)
    {
        if (sender is Entry { BindingContext: SeriesItemViewModel item })
        {
            item.ValidateName();
        }
    }

    private async Task<bool> ConfirmDelete(IReadOnlyList<MeasurementSeries> series, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        string message = series.Count == 1 ? string.Format(AppResources.DataManager_DeleteOne, series[0].Name)
            : string.Format(AppResources.DataManager_DeleteMany, series.Count);

        ConfirmDialog dialog = new(AppResources.DataManager_DeleteTitle, message, AppResources.Dialog_Delete);
        await Navigation.PushModalAsync(dialog);

        return await dialog.Result;
    }
}