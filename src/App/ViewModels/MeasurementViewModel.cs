using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using App.Models;
using App.Resources.Strings;
using App.Util;
using App.Services;
using Backend.Devices;
using Backend.Discovery;
using Backend.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Maui.Storage;

namespace App.ViewModels;

/// <summary>
/// What the banner currently reports, so that the right event can remove it again.
/// </summary>
public enum BannerSource
{
    None,
    Connection,
    Measurement
}

public sealed partial class MeasurementViewModel : ObservableObject, IDisposable
{
    private const string StartIcon = "start.png";
    private const string StopIcon = "stop.png";
    private readonly DeviceManager _deviceManager;
    private readonly DeviceConnection _deviceConnection;
    private readonly IFileSaver _fileSaver;
    private readonly IFilePicker _filePicker;
    private readonly DiagnosticsService _diagnostics;

    private BannerSource _bannerSource;

    /// <summary>
    /// Name of a device that was lost and not reconnected yet; used for the "reconnected" notice.
    /// </summary>
    private string? _lostDeviceName;

    /// <summary>
    /// Device whose diagnostics are watched for stream outages.
    /// </summary>
    private IDevice? _observedDevice;
    private bool _disposed;

    public MeasurementViewModel(DeviceManager deviceManager, DeviceConnection deviceConnection, IFileSaver fileSaver, IFilePicker filePicker, DiagnosticsService diagnostics)
    {
        _deviceManager = deviceManager ?? throw new ArgumentNullException(nameof(deviceManager));
        _deviceConnection = deviceConnection ?? throw new ArgumentNullException(nameof(deviceConnection));
        _fileSaver = fileSaver ?? throw new ArgumentNullException(nameof(fileSaver));
        _filePicker = filePicker ?? throw new ArgumentNullException(nameof(filePicker));
        _diagnostics = diagnostics ?? throw new ArgumentNullException(nameof(diagnostics));

        Table = new(Data);
        Chart = new(Data);
        Chart.PropertyChanged += OnChartPropertyChanged;

        _deviceConnection.CurrentDeviceChanged += AttachCurrentDevice;
        _deviceConnection.DeviceLost += OnDeviceLost;
        _deviceConnection.AutoConnectStarted += OnAutoConnectStarted;
        _deviceConnection.AutoConnectFinished += OnAutoConnectFinished;
        _deviceConnection.AutoConnect = true;

        AttachCurrentDevice();
    }

    /// <summary>
    /// Gets the connected device, or <see langword="null"/> when working without a device.
    /// </summary>
    public IDevice? CurrentDevice { get; private set; }

    /// <summary>
    /// Gets the device-specific view model, or <see langword="null"/> if no device is connected
    /// or its type is not supported yet. The page rebuilds its device part when this changes.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDevice))]
    public partial IDeviceMeasurementViewModel? DeviceViewModel { get; private set; }

    public bool HasDevice => DeviceViewModel is not null;

    /// <summary>
    /// Gets the text shown instead of the device's status bar when there is no usable device.
    /// </summary>
    [ObservableProperty]
    public partial string DeviceNotice { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the text of the banner above the chart, or <see langword="null"/> if it is hidden.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasBanner))]
    public partial string? BannerText { get; private set; }

    /// <summary>
    /// Gets whether the banner reports a problem (red) or only a notice (blue).
    /// </summary>
    [ObservableProperty]
    public partial bool BannerIsError { get; private set; }

    public bool HasBanner => BannerText is not null;

    /// <summary>
    /// Measurement data shared between the generic measurement page and the device-specific view model.
    /// </summary>
    public WideMeasurementTable Table { get; }

    public ChartModel Chart { get; }

    public MeasurementDataSet Data { get; } = new();

    public ObservableCollection<UiDiagnostics> Diagnostics { get; } = [];

    /// <summary>
    /// Gets the diagnostics service, e.g. to show whether there are unseen problems.
    /// </summary>
    public DiagnosticsService DiagnosticsService => _diagnostics;
    public bool HasDiagnostics => Diagnostics.Count > 0;

    public event Func<CancellationToken, Task>? DiagnosticsRequested;
    public event Func<CancellationToken, Task>? OperatingModeDialogRequested;
    public event Func<CancellationToken, Task>? AcquisitionModeDialogRequested;
    public event Func<CancellationToken, Task>? KeepDataPointDialogRequested;
    public event Func<CancellationToken, Task>? CalibrationDialogRequested;

    /// <summary>
    /// Asks whether the last, still unconfirmed series should be kept before a new measurement starts.
    /// Unlike the other dialogs, it returns the user's answer.
    /// </summary>
    public event Func<MeasurementSeries, CancellationToken, Task<KeepSeriesChoice>>? KeepLastSeriesDialogRequested;

    /// <summary>
    /// Asks whether the oldest series may be deleted because the maximum number of series is reached.
    /// Returns <see langword="true"/> if the user agreed.
    /// </summary>
    public event Func<IReadOnlyList<MeasurementSeries>, CancellationToken, Task<bool>>? DeleteOldestSeriesDialogRequested;

    /// <summary>
    /// Shows the data manager for the given view model.
    /// </summary>
    public event Func<DataManagerViewModel, CancellationToken, Task>? DataManagerDialogRequested;

    [ObservableProperty]
    public partial string PageTitle { get; set; } = AppResources.App_AppName;

    /// <summary>
    /// Gets the file that "Save" writes to: the last file opened into an empty data set, or the last
    /// file saved with all measurements. <see langword="null"/> means "Save" asks for a location.
    /// </summary>
    [ObservableProperty]
    public partial string? CurrentFilePath { get; private set; }

    partial void OnCurrentFilePathChanged(string? value)
    {
        PageTitle = value is null ? AppResources.App_AppName : $"{AppResources.App_AppName} - {Path.GetFileName(value)}";
    }

    /// <summary>
    /// Indicates whether measurement is currently active in the measurement UI.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OpenOperatingModeCommand))]
    [NotifyCanExecuteChangedFor(nameof(OpenAcquisitionModeCommand))]
    [NotifyCanExecuteChangedFor(nameof(CalibrateCommand))]
    [NotifyCanExecuteChangedFor(nameof(OpenFileCommand))]
    public partial bool IsMeasurementRunning { get; set; }

    [ObservableProperty]
    public partial string RecordingIcon { get; set; } = StartIcon;


    [ObservableProperty]
    public partial bool HasOperatingModeSelection { get; set; }

    [ObservableProperty]
    public partial bool HasKeepDataPointCommand { get; set; }

    /// <summary>
    /// Refreshes the device-specific state and the UI state derived from it.
    /// </summary>
    public void RefreshDeviceState()
    {
        HasOperatingModeSelection = DeviceViewModel?.HasOperatingModeSelection ?? false;
        HasKeepDataPointCommand = DeviceViewModel?.CanKeepDataPoint ?? false;

        DeviceViewModel?.Refresh();

        RefreshDiagnostics();

        ToggleMeasurementCommand.NotifyCanExecuteChanged();
        KeepDataPointCommand.NotifyCanExecuteChanged();
        CalibrateCommand.NotifyCanExecuteChanged();
    }

    /// <summary>
    /// Takes over the device that is currently connected (or none): creates its view model through
    /// the factory and releases the previous one. Data, chart and table are not affected.
    /// </summary>
    private void AttachCurrentDevice()
    {
        if (IsMeasurementRunning)
        {
            StopMeasurement();
        }

        IDeviceMeasurementViewModel? previous = DeviceViewModel;

        previous?.AutoStopRequested -= OnAutoStopRequested;

        CurrentDevice = _deviceManager.CurrentDevice;

        if (_observedDevice is not null)
        {
            _observedDevice.Diagnostics.DiagnosticAdded -= OnDeviceDiagnosticAdded;
        }

        _observedDevice = CurrentDevice;

        if (_observedDevice is not null)
        {
            _observedDevice.Diagnostics.DiagnosticAdded += OnDeviceDiagnosticAdded;
        }

        if (_bannerSource == BannerSource.Measurement)
        {
            HideBanner();
        }

        DeviceViewModel = DeviceViewModelFactory.Create(_deviceManager, Chart, Data);

        DeviceViewModel?.AutoStopRequested += OnAutoStopRequested;

        DeviceNotice = CurrentDevice is null ? AppResources.Device_NoDevice
            : string.Format(AppResources.Device_DeviceNotSupported, CurrentDevice.DeviceName);

        RefreshDeviceState();

        (previous as IDisposable)?.Dispose();
    }

    partial void OnDeviceViewModelChanged(IDeviceMeasurementViewModel? value)
    {
        ToggleMeasurementCommand.NotifyCanExecuteChanged();
        CalibrateCommand.NotifyCanExecuteChanged();
        OpenOperatingModeCommand.NotifyCanExecuteChanged();
        OpenAcquisitionModeCommand.NotifyCanExecuteChanged();
        KeepDataPointCommand.NotifyCanExecuteChanged();
        ConnectDeviceCommand.NotifyCanExecuteChanged();
    }

    /// <summary>
    /// Refreshes the diagnostics displayed by the measurement UI.
    /// </summary>
    public void RefreshDiagnostics()
    {
        Diagnostics.Clear();

        UiDiagnostics.AddDiagnostics(Diagnostics, _deviceManager.Diagnostics.Entries);

        if (CurrentDevice is not null)
        {
            UiDiagnostics.AddDiagnostics(Diagnostics, CurrentDevice.Diagnostics.Entries);
        }

        UiDiagnostics.AddDiagnostics(Diagnostics, _diagnostics.Entries);

        OnPropertyChanged(nameof(HasDiagnostics));
    }

    /// <summary>
    /// Releases event subscriptions and disposes the device-specific view model.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        _deviceConnection.CurrentDeviceChanged -= AttachCurrentDevice;
        _deviceConnection.AutoConnect = false;
        _deviceConnection.DeviceLost -= OnDeviceLost;
        _deviceConnection.AutoConnectStarted -= OnAutoConnectStarted;
        _deviceConnection.AutoConnectFinished -= OnAutoConnectFinished;

        if (_observedDevice is not null)
        {
            _observedDevice.Diagnostics.DiagnosticAdded -= OnDeviceDiagnosticAdded;
        }

        Chart.PropertyChanged -= OnChartPropertyChanged;

        DeviceViewModel?.AutoStopRequested -= OnAutoStopRequested;

        (DeviceViewModel as IDisposable)?.Dispose();
    }

    /// <summary>
    /// Lets the user pick a measurement file and adds its series to the existing ones.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanChangeMeasurementConfiguration))]
    private async Task OpenFile(CancellationToken ct)
    {
        FileResult? picked = await _filePicker.PickAsync(new PickOptions
        {
            PickerTitle = AppResources.App_OpenFile,
            FileTypes = MeasurementFileTypes
        });

        if (picked is null)
        {
            return;
        }

        IReadOnlyList<MeasurementSeries> loaded;

        try
        {
            await using Stream stream = await picked.OpenReadAsync();
            loaded = await MeasurementFile.Read(stream, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            await UserMessages.ShowErrorAsync(
                string.Format(AppResources.File_CannotOpen, picked.FileName), ex,
                "APP.FILE.OPEN_FAILED", DiagnosticCategory.Files);
            return;
        }

        if (loaded.Count == 0 || !await EnsureSeriesCapacity(loaded.Count, ct))
        {
            return;
        }

        bool wasEmpty = Data.Series.Count == 0;
        Data.AddLoaded(loaded);

        if (!loaded.Any(series => series.XAxis == Chart.XAxis && series.YAxis == Chart.YAxis))
        {
            Chart.ShowAxesOf(loaded[0], Path.GetFileNameWithoutExtension(picked.FileName));
        }

        CurrentFilePath = wasEmpty ? picked.FullPath : null;
    }

    /// <summary>
    /// Connects a device while the page is open, if exactly one supported device is attached.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanConnectDevice))]
    private async Task ConnectDevice(CancellationToken ct)
    {
        DeviceConnectResult result;

        try
        {
            result = await _deviceConnection.ConnectSingle(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            await UserMessages.ShowErrorAsync(AppResources.DeviceSelection_ConnectionFailed, ex,
                "APP.DEVICE.CONNECT_FAILED", DiagnosticCategory.Connection);
            return;
        }

        string? message = result switch
        {
            DeviceConnectResult.NoDeviceFound => AppResources.DeviceSelection_NoDevicesFound,
            DeviceConnectResult.SeveralDevicesFound => AppResources.DeviceSelection_SeveralDevicesFound,
            DeviceConnectResult.InitializationFailed => string.Format(AppResources.DeviceSelection_InitializationFailed, CurrentDevice?.DeviceName),
            _ => null
        };

        if (message is not null)
        {
            await UserMessages.ShowMessageAsync(AppResources.DeviceSelection_ConnectDevice, message);
        }
    }

    private bool CanConnectDevice()
    {
        return !HasDevice && !_deviceConnection.IsConnecting;
    }

    /// <summary>
    /// File types offered by the open dialog: only the app's own measurement files.
    /// </summary>
    private static readonly FilePickerFileType MeasurementFileTypes = new(new Dictionary<DevicePlatform, IEnumerable<string>>
    {
        {DevicePlatform.WinUI, [MeasurementFile.Extension]},
        {DevicePlatform.MacCatalyst, ["public data"]}
    });

    /// <summary>
    /// Saves all measurements to the current file without asking. Without a current file,
    /// behaves like "Save as".
    /// </summary>
    [RelayCommand]
    private async Task SaveFile(CancellationToken ct)
    {
        if (Data.Series.Count == 0)
        {
            return;
        }

        if (CurrentFilePath is null)
        {
            await SaveFileAs(ct);
            return;
        }

        try
        {
            using MemoryStream stream = new();
            await MeasurementFile.Write(stream, Data.Series, ct);
            await File.WriteAllBytesAsync(CurrentFilePath, stream.ToArray(), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            await UserMessages.ShowErrorAsync(
                string.Format(AppResources.File_CannotSave, Path.GetFileName(CurrentFilePath)), ex,
                "APP.FILE.SAVE_FAILED", DiagnosticCategory.Files);
            return;
        }

        foreach (MeasurementSeries series in Data.Series)
        {
            series.IsConfirmed = true;
        }
    }

    /// <summary>
    /// Asks for a location: directly for a single measurement, otherwise via the data manager
    /// with all measurements preselected.
    /// </summary>
    [RelayCommand]
    private async Task SaveFileAs(CancellationToken ct)
    {
        switch (Data.Series.Count)
        {
            case 0:
                return;
            case 1:
                await SaveSeries([Data.Series[0]], ct);
                return;
            default:
                await ShowDataManager(selectAll: true, ct);
                return;
        }
    }

    /// <summary>
    /// Exports as CSV: directly for a single measurement, otherwise via the data manager with all
    /// measurements preselected.
    /// </summary>
    [RelayCommand]
    private async Task ExportData(CancellationToken ct)
    {
        switch (Data.Series.Count)
        {
            case 0:
                return;
            case 1:
                await ExportSeries([Data.Series[0]], ct);
                return;
            default:
                await ShowDataManager(selectAll: true, ct);
                return;
        }
    }

    /// <summary>
    /// Opens the operating-mode dialog when measurement is not running.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanConfigureDevice))]
    private async Task OpenOperatingMode(CancellationToken ct)
    {
        if (DeviceViewModel is not { HasOperatingModeSelection: true })
        {
            return;
        }

        if (OperatingModeDialogRequested is null)
        {
            throw new InvalidOperationException("No operating mode dialog is registered.");
        }

        await OperatingModeDialogRequested(ct);
        RefreshDeviceState();
    }

    /// <summary>
    /// Opens the acquisition-mode dialog when measurement is not running.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanConfigureDevice))]
    private async Task OpenAcquisitionMode(CancellationToken ct)
    {
        if (AcquisitionModeDialogRequested is null)
        {
            throw new InvalidOperationException("No acquisition mode dialog is registered.");
        }

        await AcquisitionModeDialogRequested(ct);
        RefreshDeviceState();
    }

    /// <summary>
    /// Opens the calibration dialog when calibration is supported and measurement is not running.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanCalibrate))]
    private async Task Calibrate(CancellationToken ct)
    {
        if (CurrentDevice is not { CanCalibrate: true })
        {
            await UserMessages.ShowMessageAsync(AppResources.Device_Calibrate, AppResources.Dialog_CannotCalibrate);

            return;
        }

        if (CalibrationDialogRequested is null)
        {
            throw new InvalidOperationException("No calibration dialog is registered.");
        }

        await CalibrationDialogRequested(ct);

        RefreshDeviceState();
    }

    /// <summary>
    /// Starts or stops the measurement. Before starting, an unconfirmed last series is resolved.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanToggleMeasurement))]
    private async Task ToggleMeasurement(CancellationToken ct)
    {
        if (IsMeasurementRunning)
        {
            StopMeasurement();
            return;
        }

        if (!await ResolveUnconfirmedSeries(ct))
        {
            return;
        }

        if (!await EnsureSeriesCapacity(1, ct))
        {
            return;
        }

        StartMeasurement();
    }

    private void StartMeasurement()
    {
        IsMeasurementRunning = true;
        RecordingIcon = StopIcon;

        DeviceViewModel?.OnMeasurementStarted();

        RefreshDeviceState();
    }

    private void StopMeasurement()
    {
        IsMeasurementRunning = false;
        RecordingIcon = StartIcon;

        DeviceViewModel?.OnMeasurementStopped();
        Data.FreezeLive();

        RefreshDeviceState();
    }

    private async Task<bool> ResolveUnconfirmedSeries(CancellationToken ct)
    {
        MeasurementSeries? last = Data.UnconfirmedSeries;

        if (last is null)
        {
            return true;
        }

        if (KeepLastSeriesDialogRequested is null)
        {
            throw new InvalidOperationException("No keep-last-series dialog is registered.");
        }

        KeepSeriesChoice choice = await KeepLastSeriesDialogRequested(last, ct);

        switch (choice)
        {
            case KeepSeriesChoice.Keep:
                last.IsConfirmed = true;
                return true;

            case KeepSeriesChoice.Discard:
                Data.Remove(last);
                return true;

            default:
                return false;
        }
    }

    /// <summary>
    /// Makes room for the given number of new series if the maximum would be exceeded,
    /// after asking the user to delete the oldest ones.
    /// </summary>
    /// <returns><see langword="false"/> if the user cancelled.</returns>
    private async Task<bool> EnsureSeriesCapacity(int needed, CancellationToken ct)
    {
        int toDelete = Data.Series.Count + needed - MeasurementDataSet.MaximumSeriesCount;

        if (toDelete <= 0)
        {
            return true;
        }

        if (DeleteOldestSeriesDialogRequested is null)
        {
            throw new InvalidOperationException("No delete-oldest-series dialog is registered.");
        }

        List<MeasurementSeries> oldest = [.. Data.Series.Take(toDelete)];

        if (!await DeleteOldestSeriesDialogRequested(oldest, ct))
        {
            return false;
        }

        foreach (MeasurementSeries series in oldest)
        {
            Data.Remove(series);
        }

        return true;
    }

    /// <summary>
    /// Asks for a file location and saves the given series there. Saved series count as kept.
    /// </summary>
    /// <returns><see langword="true"/> if the file was written.</returns>
    private async Task<bool> SaveSeries(IReadOnlyList<MeasurementSeries> series, CancellationToken ct)
    {
        if (series.Count == 0)
        {
            return false;
        }

        using MemoryStream stream = new();
        await MeasurementFile.Write(stream, series, ct);
        stream.Position = 0;

        FileSaverResult result = await _fileSaver.SaveAsync(SuggestFileName(series, MeasurementFile.Extension), stream, ct);

        if (!result.IsSuccessful)
        {
            if (result.Exception is not null)
            {
                _diagnostics.ReportException("APP.FILE.SAVE_DIALOG_NOT_COMPLETED", DiagnosticCategory.Files,
                    "The save dialog did not complete.", result.Exception,
                    operation: "Save file", severity: DiagnosticSeverity.Information);
            }
            return false;
        }

        foreach (MeasurementSeries item in series)
        {
            item.IsConfirmed = true;
        }

        if (series.Count == Data.Series.Count)
        {
            CurrentFilePath = result.FilePath;
        }

        return true;
    }

    /// <summary>
    /// Asks for a location and exports the given series as CSV. Exporting does not count as keeping,
    /// because a CSV file cannot be opened again.
    /// </summary>
    /// <returns><see langword="true"/> if the file was written.</returns>
    private async Task<bool> ExportSeries(IReadOnlyList<MeasurementSeries> series, CancellationToken ct)
    {
        if (series.Count == 0)
        {
            return false;
        }

        using MemoryStream stream = new();
        await CsvExport.Write(stream, series, CultureInfo.CurrentCulture, ct);
        stream.Position = 0;

        FileSaverResult result = await _fileSaver.SaveAsync(SuggestFileName(series, CsvExport.Extension), stream, ct);

        if (!result.IsSuccessful)
        {
            if (result.Exception is not null)
            {
                _diagnostics.ReportException("APP.FILE.SAVE_DIALOG_NOT_COMPLETED", DiagnosticCategory.Files,
                    "The save dialog did not complete.", result.Exception,
                    operation: "Save file", severity: DiagnosticSeverity.Information);
            }
            return false;
        }

        return true;
    }

    /// <summary>
    /// Suggests a file name: the series name for a single series, otherwise a name with today's date.
    /// Characters that are not allowed in file names are replaced by '_'.
    /// </summary>
    private static string SuggestFileName(IReadOnlyList<MeasurementSeries> series, string extension)
    {
        string name = series.Count == 1 ? series[0].Name : $"{AppResources.File_DefaultName}_{DateTime.Now:yyMMdd}";

        char[] invalid = Path.GetInvalidFileNameChars();
        string safeName = string.Concat(name.Select(c => invalid.Contains(c) ? '_' : c));

        return safeName + extension;
    }

    /// <summary>
    /// Opens the dialog for capturing the current value as a data point.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanKeepDataPoint))]
    private async Task KeepDataPoint(CancellationToken ct)
    {
        if (DeviceViewModel is not { CanKeepDataPoint: true })
        {
            await UserMessages.ShowMessageAsync(AppResources.Device_KeepDataPoint, AppResources.Dialog_CannotKeepDataPoint);
            return;
        }

        if (KeepDataPointDialogRequested is null)
        {
            throw new InvalidOperationException("No keep data point dialog registered.");
        }

        await KeepDataPointDialogRequested(ct);

        RefreshDeviceState();
    }

    /// <summary>
    /// Automatically adjusts the Y-axis to the current measurement data.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanUseChartTools))]
    private void AutoscaleYAxis()
    {
        Chart.AutoscaleYAxis();
    }

    /// <summary>
    /// Automatically adjusts the chart axes to show the complete measurement data.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanUseChartTools))]
    private void AutoscaleFull()
    {
        Chart.AutoscaleFull();
    }

    [RelayCommand(CanExecute = nameof(CanUseChartTools))]
    private Task ShowCrosshairs()
    {
        return UserMessages.ShowNotImplementedAsync(AppResources.App_CrossHairs);
    }

    [RelayCommand]
    private Task OpenDataManager(CancellationToken ct)
    {
        return ShowDataManager(selectAll: false, ct);
    }

    private async Task ShowDataManager(bool selectAll, CancellationToken ct)
    {
        if (DataManagerDialogRequested is null)
        {
            throw new InvalidOperationException("No data manager dialog is registered.");
        }

        await DataManagerDialogRequested(new DataManagerViewModel(Data, SaveSeries, ExportSeries, selectAll), ct);
    }

    [RelayCommand]
    private Task OpenAnalysis()
    {
        return UserMessages.ShowNotImplementedAsync(AppResources.App_DataAnalysis);
    }

    /// <summary>
    /// Refreshes the diagnostics and opens the diagnostics dialog.
    /// </summary>
    [RelayCommand]
    private async Task OpenDiagnostics(CancellationToken ct)
    {
        RefreshDiagnostics();
        _diagnostics.MarkSeen();

        if (DiagnosticsRequested is null)
        {
            throw new InvalidOperationException("No diagnostics dialog is registered.");
        }

        await DiagnosticsRequested(ct);
    }

    [RelayCommand]
    private Task OpenSettings()
    {
        return UserMessages.ShowNotImplementedAsync("Test: synchronous error");
    }

    [RelayCommand]
    private async Task OpenAbout()
    {
        await Task.Delay(100);
        throw new InvalidOperationException("Test: error after await");
    }

    [RelayCommand]
    private Task OpenHelp()
    {
        return UserMessages.ShowNotImplementedAsync(AppResources.App_Help);
    }

    /// <summary>
    /// Determines whether measurement configuration can currently be changed.
    /// </summary>
    private bool CanChangeMeasurementConfiguration()
    {
        return !IsMeasurementRunning;
    }

    /// <summary>
    /// Determines whether chart tools can currently be used.
    /// </summary>
    private bool CanUseChartTools()
    {
        return Chart.DisplayedSeries.Any(series => series.Count > 0);
    }

    /// <summary>
    /// Determines whether device settings (operating mode, acquisition mode) can be changed.
    /// </summary>
    private bool CanConfigureDevice()
    {
        return HasDevice && !IsMeasurementRunning;
    }

    /// <summary>
    /// Determines whether calibration can currently be started.
    /// </summary>
    private bool CanCalibrate()
    {
        return !IsMeasurementRunning && HasDevice && CurrentDevice is { CanCalibrate: true };
    }

    /// <summary>
    /// Determines whether measurement can currently be started or stopped.
    /// </summary>
    private bool CanToggleMeasurement()
    {
        return DeviceViewModel?.CanStartMeasurement ?? false;
    }

    /// <summary>
    /// Determines whether a data point can currently be captured.
    /// </summary>
    private bool CanKeepDataPoint()
    {
        return IsMeasurementRunning;
    }

    /// <summary>
    /// Stops the measurement when the device-specific view model requests an automatic stop.
    /// </summary>
    private void OnAutoStopRequested()
    {
        if (IsMeasurementRunning)
        {
            StopMeasurement();
        }
    }

    /// <summary>
    /// Re-evaluates the chart tool buttons whenever the displayed series change.
    /// </summary>
    private void OnChartPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(ChartModel.DisplayedSeries))
        {
            return;
        }

        AutoscaleYAxisCommand.NotifyCanExecuteChanged();
        AutoscaleFullCommand.NotifyCanExecuteChanged();
        ShowCrosshairsCommand.NotifyCanExecuteChanged();
    }

    private void OnDeviceLost(string deviceName)
    {
        _lostDeviceName = deviceName;

        ShowBanner(string.Format(AppResources.Banner_DeviceLost, deviceName), isError: true, BannerSource.Connection);

    }

    private void OnAutoConnectStarted(string deviceName)
    {
        ShowBanner(string.Format(AppResources.Banner_Connecting, deviceName), isError: false, BannerSource.Connection);
        ConnectDeviceCommand.NotifyCanExecuteChanged();
    }

    private void OnAutoConnectFinished(DeviceConnectResult result, Exception? error)
    {
        ConnectDeviceCommand.NotifyCanExecuteChanged();

        string deviceName = CurrentDevice?.DeviceName ?? _lostDeviceName ?? string.Empty;

        if (result == DeviceConnectResult.Ready)
        {
            if (_lostDeviceName is not null && HasDevice)
            {
                ShowBanner(string.Format(AppResources.Banner_Reconnected, deviceName), isError: false, BannerSource.Connection);
            }
            else
            {
                HideBanner();
            }

            _lostDeviceName = null;
            return;
        }

        if (error is not null)
        {
            _diagnostics.ReportException("APP.DEVICE.AUTO_CONNECT_FAILED", DiagnosticCategory.Connection,
                $"The device '{deviceName}' could not be connected automatically.", error, messageArguments: [deviceName]);
        }

        ShowBanner(string.Format(AppResources.Banner_ConnectFailed, deviceName), isError: true, BannerSource.Connection);
    }

    /// <summary>
    /// Shows or removes the "no data" banner. Called on any thread by the device's diagnostics.
    /// By convention, a device reports a stream outage as an error in the measurement category,
    /// and its end as an entry whose code ends with ".RECOVERED".
    /// </summary>
    private void OnDeviceDiagnosticAdded(DiagnosticEntry entry)
    {
        if (entry.Category != DiagnosticCategory.Measurement)
        {
            return;
        }

        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (entry.Severity >= DiagnosticSeverity.Error)
            {
                ShowBanner(string.Format(AppResources.Banner_NoData, CurrentDevice?.DeviceName), isError: true, BannerSource.Measurement);
            }
            else if (entry.Code.EndsWith(".RECOVERED", StringComparison.Ordinal) && _bannerSource == BannerSource.Measurement)
            {
                HideBanner();
            }
        });
    }

    private void ShowBanner(string text, bool isError, BannerSource source)
    {
        BannerIsError = isError;
        BannerText = text;
        _bannerSource = source;
    }

    private void HideBanner()
    {
        BannerText = null;
        _bannerSource = BannerSource.None;
    }

    [RelayCommand]
    private void DismissBanner()
    {
        HideBanner();
    }
}