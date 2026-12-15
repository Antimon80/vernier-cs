using App.ViewModels;
using App.Resources.Strings;
using App.Services;
using Backend.Diagnostics;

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
        if (sender is not Button button || button.BindingContext is not DeviceSelectionItem item)
        {
            return;
        }

        try
        {
            await _viewModel.ConnectDeviceAsync(item.Index);
            await OpenMeasurementPage();
        }
        catch (Exception ex)
        {
            await UserMessages.ShowErrorAsync(AppResources.DeviceSelection_ConnectionFailed, ex,
                "APP.DEVICE.CONNECT_FAILED", DiagnosticCategory.Connection);
        }
    }

    private async void OnContinueWithoutDeviceClicked(object? sender, EventArgs e)
    {
        await OpenMeasurementPage();
    }

    private async Task OpenMeasurementPage()
    {
        Page nextPage = Handler!.MauiContext!.Services.GetRequiredService<MeasurementPage>();

        NavigationPage.SetHasBackButton(nextPage, false);
        await Navigation.PushAsync(nextPage);
    }
}