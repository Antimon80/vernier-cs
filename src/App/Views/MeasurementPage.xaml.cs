using App.ViewModels;
using App.Models;
using App.Resources.Strings;
using Microsoft.Maui.Controls;

namespace App.Views;

public partial class MeasurementPage : ContentPage
{
    private readonly MeasurementViewModel _viewModel;
    private readonly IDeviceUiProvider? _uiProvider;

    public MeasurementPage(MeasurementViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        BindingContext = _viewModel;

        _viewModel.DiagnosticsRequested += ShowDiagnosticsDialog;
        _viewModel.KeepLastSeriesDialogRequested += ShowKeepLastSeriesDialog;
        _viewModel.DeleteOldestSeriesDialogRequested += ShowDeleteOldestSeriesDialog;
        _viewModel.DataManagerDialogRequested += ShowDataManagerDialog;

        _uiProvider = _viewModel.DeviceViewModel is null ? null : DeviceUiProviderFactory.Create(_viewModel.DeviceViewModel);

        RegisterDeviceDialogs();
        LoadDeviceContent();
    }

    /// <summary>
    /// Registers the device-specific dialogs with the generic measurement view model.
    /// </summary>
    private void RegisterDeviceDialogs()
    {
        _viewModel.OperatingModeDialogRequested += ct => _uiProvider?.ShowOperatingModeDialog(Navigation, ct) ?? Task.CompletedTask;
        _viewModel.AcquisitionModeDialogRequested += ct => _uiProvider?.ShowAcquisitionModeDialog(Navigation, ct) ?? Task.CompletedTask;
        _viewModel.CalibrationDialogRequested += ct => _uiProvider?.ShowCalibrationDialog(Navigation, ct) ?? Task.CompletedTask;
        _viewModel.KeepDataPointDialogRequested += ct => _uiProvider?.ShowKeepDataPointDialog(Navigation, ct) ?? Task.CompletedTask;
    }

    /// <summary>
    /// Shows the device's status bar, or a notice when there is no usable device.
    /// </summary>
    private void LoadDeviceContent()
    {
        if (_uiProvider is not null)
        {
            DeviceContentHost.Content = _uiProvider.CreateMeasurementView();
            return;
        }

        Label notice = new()
        {
            FontSize = 18,
            TextColor = Colors.Grey,
            Padding = new Thickness(8, 4)
        };
        notice.SetBinding(Label.TextProperty, nameof(MeasurementViewModel.DeviceNotice));
    }

    /// <summary>
    /// Refreshes the diagnostics and displays them in a modal dialog.
    /// </summary>
    private async Task ShowDiagnosticsDialog(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        _viewModel.RefreshDiagnostics();
        DiagnosticsDialog dialog = new(_viewModel.Diagnostics);

        await Navigation.PushModalAsync(dialog);
    }

    private async Task<KeepSeriesChoice> ShowKeepLastSeriesDialog(MeasurementSeries series, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        KeepSeriesDialog dialog = new(series);
        await Navigation.PushModalAsync(dialog);

        return await dialog.Result;
    }

    /// <summary>
    /// Asks whether the oldest series may be deleted to make room for new ones.
    /// </summary>
    private async Task<bool> ShowDeleteOldestSeriesDialog(IReadOnlyList<MeasurementSeries> oldest, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        string message = oldest.Count == 1
            ? string.Format(AppResources.SeriesLimit_Message, MeasurementDataSet.MaximumSeriesCount, oldest[0].Name)
            : string.Format(AppResources.SeriesLimit_MessageMany, MeasurementDataSet.MaximumSeriesCount, oldest.Count);

        ConfirmDialog dialog = new(AppResources.SeriesLimit_Title, message, AppResources.Dialog_Delete);
        await Navigation.PushModalAsync(dialog);

        return await dialog.Result;
    }

    /// <summary>
    /// Shows the data manager. Changes take effect immediately, so there is no result to wait for.
    /// </summary>
    private async Task ShowDataManagerDialog(DataManagerViewModel viewModel, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        await Navigation.PushModalAsync(new DataManagerDialog(viewModel));
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        _viewModel.RefreshDeviceState();
    }
}