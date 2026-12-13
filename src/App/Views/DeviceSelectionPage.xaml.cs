using App.ViewModels;
using App.Resources.Strings;
using App.Util;
using Backend.Util;

namespace App.Views;

public partial class DeviceSelectionPage : ContentPage
{
    private readonly DeviceSelectionViewModel _viewModel;
    private bool _hasSearched;

    public DeviceSelectionPage(DeviceSelectionViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_hasSearched)
        {
            return;
        }

        _hasSearched = true;
        await _viewModel.DiscoverDevicesAsync();
    }

    private async void OnDeviceButtonClicked(object? sender, EventArgs e)
    {
        if (sender is not Button button ||
            button.BindingContext is not DeviceSelectionItem item)
        {
            return;
        }

        try
        {
            await _viewModel.ConnectDeviceAsync(item.Index);

            IServiceProvider services = Handler!.MauiContext!.Services;

            Page nextPage = services.GetRequiredService<MeasurementPage>();

            NavigationPage.SetHasBackButton(nextPage, false);
            await Navigation.PushAsync(nextPage);
        }
        catch (Exception ex)
        {
            await ViewModelHelpers.ShowErrorAsync(AppResources.DeviceSelection_ConnectionFailed, ex,
                "APP.DEVICE.CONNECT_FAILED", DiagnosticCategory.Connection);
        }
    }
}