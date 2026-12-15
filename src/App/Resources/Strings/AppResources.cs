using System.Globalization;
using System.Resources;

namespace App.Resources.Strings;

public static class AppResources
{
    private static readonly ResourceManager ResourceManager =
        new("App.Resources.Strings.AppResources", typeof(AppResources).Assembly);

    public static CultureInfo? Culture { get; set; }

    private static string GetString(string name)
    {
        return ResourceManager.GetString(name, Culture)
            ?? $"!{name}!";
    }

    /// <summary>
    /// Returns the text for a key built at runtime (e.g. from a diagnostic code), or null if there is none.
    /// Unlike the properties, a missing key is not an error here: the caller has a fallback.
    /// </summary>
    public static string? TryGetString(string name)
    {
        return ResourceManager.GetString(name, Culture);
    }

    // device selection
    public static string DeviceSelection_Title => GetString(nameof(DeviceSelection_Title));
    public static string DeviceSelection_Searching => GetString(nameof(DeviceSelection_Searching));
    public static string DeviceSelection_NoDevicesFound => GetString(nameof(DeviceSelection_NoDevicesFound));
    public static string DeviceSelection_DeviceFoundSingular => GetString(nameof(DeviceSelection_DeviceFoundSingular));
    public static string DeviceSelection_DeviceFoundPlural => GetString(nameof(DeviceSelection_DeviceFoundPlural));
    public static string DeviceSelection_Refreshing => GetString(nameof(DeviceSelection_Refreshing));
    public static string DeviceSelection_Connecting => GetString(nameof(DeviceSelection_Connecting));
    public static string DeviceSelection_Initializing => GetString(nameof(DeviceSelection_Initializing));
    public static string DeviceSelection_Connected => GetString(nameof(DeviceSelection_Connected));
    public static string DeviceSelection_ConnectedToDevice => GetString(nameof(DeviceSelection_ConnectedToDevice));
    public static string DeviceSelection_ConnectionFailed => GetString(nameof(DeviceSelection_ConnectionFailed));
    public static string DeviceSelection_ConnectionFailedWithDetails => GetString(nameof(DeviceSelection_ConnectionFailedWithDetails));
    public static string DeviceSelection_DiscoveryFailed => GetString(nameof(DeviceSelection_DiscoveryFailed));
    public static string DeviceSelection_DiscoveryFailedWithDetails => GetString(nameof(DeviceSelection_DiscoveryFailedWithDetails));
    public static string DeviceSelection_InitializationFailed => GetString(nameof(DeviceSelection_InitializationFailed));
    public static string DeviceSelection_ContinueWithoutDevice => GetString(nameof(DeviceSelection_ContinueWithoutDevice));
    public static string DeviceSelection_SeveralDevicesFound => GetString(nameof(DeviceSelection_SeveralDevicesFound));
    public static string DeviceSelection_ConnectDevice => GetString(nameof(DeviceSelection_ConnectDevice));

    // status
    public static string Spectrometer_NotCalibrated => GetString(nameof(Spectrometer_NotCalibrated));
    public static string Device_IsInitialized => GetString(nameof(Device_IsInitialized));
    public static string Spectrometer_IsCalibrated => GetString(nameof(Spectrometer_IsCalibrated));
    public static string Spectrometer_WhiteLamp => GetString(nameof(Spectrometer_WhiteLamp));
    public static string Spectrometer_CurrentOperatingMode => GetString(nameof(Spectrometer_CurrentOperatingMode));
    public static string Device_NoDevice => GetString(nameof(Device_NoDevice));
    public static string Device_DeviceNotSupported => GetString(nameof(Device_DeviceNotSupported));

    // common dialogs
    public static string Dialog_ErrorTitle => GetString(nameof(Dialog_ErrorTitle));
    public static string Dialog_Ok => GetString(nameof(Dialog_Ok));
    public static string Dialog_Cancel => GetString(nameof(Dialog_Cancel));
    public static string Dialog_Close => GetString(nameof(Dialog_Close));
    public static string Dialog_Delete => GetString(nameof(Dialog_Delete));
    public static string Dialog_CannotCalibrate => GetString(nameof(Dialog_CannotCalibrate));
    public static string Dialog_CannotKeepDataPoint => GetString(nameof(Dialog_CannotKeepDataPoint));
    public static string Dialog_ShowDetails => GetString(nameof(Dialog_ShowDetails));
    public static string Dialog_HideDetails => GetString(nameof(Dialog_HideDetails));
    public static string Dialog_CopyDetails => GetString(nameof(Dialog_CopyDetails));
    public static string Dialog_LogHint => GetString(nameof(Dialog_LogHint));

    // DataManager
    public static string DataManager_Empty => GetString(nameof(DataManager_Empty));
    public static string DataManager_SelectAll => GetString(nameof(DataManager_SelectAll));
    public static string DataManager_DeleteTitle => GetString(nameof(DataManager_DeleteTitle));
    public static string DataManager_DeleteOne => GetString(nameof(DataManager_DeleteOne));
    public static string DataManager_DeleteMany => GetString(nameof(DataManager_DeleteMany));
    public static string KeepSeries_Title => GetString(nameof(KeepSeries_Title));
    public static string KeepSeries_Question => GetString(nameof(KeepSeries_Question));
    public static string KeepSeries_Keep => GetString(nameof(KeepSeries_Keep));
    public static string KeepSeries_Discard => GetString(nameof(KeepSeries_Discard));
    public static string SeriesLimit_Title => GetString(nameof(SeriesLimit_Title));
    public static string SeriesLimit_Message => GetString(nameof(SeriesLimit_Message));
    public static string SeriesLimit_MessageMany => GetString(nameof(SeriesLimit_MessageMany));

    // File Management
    public static string File_DefaultName => GetString(nameof(File_DefaultName));
    public static string File_CannotOpen => GetString(nameof(File_CannotOpen));
    public static string File_CannotSave => GetString(nameof(File_CannotSave));

    // tooltips
    public static string App_OpenFile => GetString(nameof(App_OpenFile));
    public static string App_SaveFile => GetString(nameof(App_SaveFile));
    public static string App_SaveFileAs => GetString(nameof(App_SaveFileAs));
    public static string App_Print => GetString(nameof(App_Print));
    public static string App_ExportData => GetString(nameof(App_ExportData));
    public static string App_ImportData => GetString(nameof(App_ImportData));
    public static string Device_ToggleMeasurement => GetString(nameof(Device_ToggleMeasurement));
    public static string Device_KeepDataPoint => GetString(nameof(Device_KeepDataPoint));
    public static string Device_Calibrate => GetString(nameof(Device_Calibrate));
    public static string Device_OperatingMode => GetString(nameof(Device_OperatingMode));
    public static string Device_AcquisitionMode => GetString(nameof(Device_AcquisitionMode));
    public static string App_AutoscaleY => GetString(nameof(App_AutoscaleY));
    public static string App_AutoscaleFull => GetString(nameof(App_AutoscaleFull));
    public static string App_CrossHairs => GetString(nameof(App_CrossHairs));
    public static string App_DataManagement => GetString(nameof(App_DataManagement));
    public static string App_DataAnalysis => GetString(nameof(App_DataAnalysis));
    public static string Device_Diagnostics => GetString(nameof(Device_Diagnostics));
    public static string App_Settings => GetString(nameof(App_Settings));
    public static string App_About => GetString(nameof(App_About));
    public static string App_Help => GetString(nameof(App_Help));

    // chart and table
    public static string Spectrometer_FullSpectrum => GetString(nameof(Spectrometer_FullSpectrum));
    public static string Device_TimeResolved => GetString(nameof(Device_TimeResolved));
    public static string Device_EventTriggered => GetString(nameof(Device_EventTriggered));
    public static string Spectrometer_Wavelength => GetString(nameof(Spectrometer_Wavelength));
    public static string App_TimeAxis => GetString(nameof(App_TimeAxis));
    public static string Spectrometer_ConcentrationAxis => GetString(nameof(Spectrometer_ConcentrationAxis));
    public static string Spectrometer_RawCounts => GetString(nameof(Spectrometer_RawCounts));
    public static string Spectrometer_Intensity => GetString(nameof(Spectrometer_Intensity));
    public static string Spectrometer_Transmittance => GetString(nameof(Spectrometer_Transmittance));
    public static string Spectrometer_Absorbance => GetString(nameof(Spectrometer_Absorbance));
    public static string Device_NoDataYet => GetString(nameof(Device_NoDataYet));

    // banner above the chart
    public static string Banner_DeviceLost => GetString(nameof(Banner_DeviceLost));
    public static string Banner_Connecting => GetString(nameof(Banner_Connecting));
    public static string Banner_Reconnected => GetString(nameof(Banner_Reconnected));
    public static string Banner_ConnectFailed => GetString(nameof(Banner_ConnectFailed));
    public static string Banner_NoData => GetString(nameof(Banner_NoData));
    public static string Banner_Details => GetString(nameof(Banner_Details));

    // common device settings
    public static string Device_DeviceType => GetString(nameof(Device_DeviceType));
    public static string Device_MeasurementRange => GetString(nameof(Device_MeasurementRange));

    // spectrometer operating mode
    public static string OperatingMode_Absorbance => GetString(nameof(OperatingMode_Absorbance));
    public static string OperatingMode_Transmittance => GetString(nameof(OperatingMode_Transmittance));
    public static string OperatingMode_Fluorescence405 => GetString(nameof(OperatingMode_Fluorescence405));
    public static string OperatingMode_Fluorescence500 => GetString(nameof(OperatingMode_Fluorescence500));
    public static string OperatingMode_Emission => GetString(nameof(OperatingMode_Emission));
    public static string OperatingMode_RawCounts => GetString(nameof(OperatingMode_RawCounts));
    public static string OperatingMode_IntegrationTime => GetString(nameof(OperatingMode_IntegrationTime));
    public static string OperatingMode_DialogTitle => GetString(nameof(OperatingMode_DialogTitle));

    // spectrometer acquisition mode
    public static string AcquisitionMode_DialogTitle => GetString(nameof(AcquisitionMode_DialogTitle));
    public static string AcquisitionMode_Duration => GetString(nameof(AcquisitionMode_Duration));
    public static string AcquisitionMode_ContinuousCollection => GetString(nameof(AcquisitionMode_ContinuousCollection));
    public static string AcquisitionMode_ColumnName => GetString(nameof(AcquisitionMode_ColumnName));
    public static string AcquisitionMode_ColumnNameLong => GetString(nameof(AcquisitionMode_ColumnNameLong));
    public static string AcquisitionMode_ColumnNameShort => GetString(nameof(AcquisitionMode_ColumnNameShort));
    public static string AcquisitionMode_Unit => GetString(nameof(AcquisitionMode_Unit));
    public static string AcquisitionMode_Concentration => GetString(nameof(AcquisitionMode_Concentration));
    public static string AcquisitionMode_OtherUnit => GetString(nameof(AcquisitionMode_OtherUnit));
    public static string AcquisitionMode_Wavelength => GetString(nameof(AcquisitionMode_Wavelength));

    // spectrometer calibration dialog
    public static string CalibrationDialog_DialogTitle => GetString(nameof(CalibrationDialog_DialogTitle));
    public static string CalibrationDialog_SkipWarmup => GetString(nameof(CalibrationDialog_SkipWarmup));
    public static string CalibrationDialog_FinishCalibration => GetString(nameof(CalibrationDialog_FinishCalibration));
    public static string Spectrometer_WarmupTimeElapsed => GetString(nameof(Spectrometer_WarmupTimeElapsed));
    public static string Spectrometer_InsertBlank => GetString(nameof(Spectrometer_InsertBlank));

    // diagnostics dialog
    public static string Diagnostics_DialogTitle => GetString(nameof(Diagnostics_DialogTitle));
    public static string Diagnostics_NoEntries => GetString(nameof(Diagnostics_NoEntries));
    public static string Error_Unexpected => GetString(nameof(Error_Unexpected));

    // miscellaneous
    public static string App_AppName => GetString(nameof(App_AppName));
}