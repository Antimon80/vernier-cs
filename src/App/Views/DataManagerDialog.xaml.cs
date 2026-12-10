using App.ViewModels;

namespace App.Views;

public partial class DataManagerDialog : ContentPage
{
    public DataManagerDialog(DataManagerViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    private async void OkClicked(object? sender, EventArgs e)
    {
        await Navigation.PopModalAsync();
    }
}