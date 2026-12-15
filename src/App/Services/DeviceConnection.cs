using Backend.Devices;
using Backend.Discovery;

namespace App.Services;

/// <summary>
/// Result of an attempt to connect a device.
/// </summary>
public enum DeviceConnectResult
{
    /// <summary>Connected, initialized and streaming; ready to measure.</summary>
    Ready,

    /// <summary>Connected, but initialization failed. Details are in the device's diagnostics.</summary>
    InitializationFailed,

    /// <summary>An exception occurred while connecting.</summary>
    Failed,

    NoDeviceFound,
    SeveralDevicesFound
}

/// <summary>
/// Connects, initializes and starts devices for the whole app, tells listeners when the current
/// device changes or is lost, and reconnects automatically when exactly one device appears.
/// All events are raised on the UI thread.
/// </summary>
public sealed class DeviceConnection
{
    private readonly DeviceManager _deviceManager;

    public DeviceConnection(DeviceManager deviceManager)
    {
        _deviceManager = deviceManager ?? throw new ArgumentNullException(nameof(deviceManager));

        _deviceManager.CurrentDeviceLost += OnCurrentDeviceLost;
        _deviceManager.DevicesChanged += OnDevicesChanged;
    }

    public IDevice? CurrentDevice => _deviceManager.CurrentDevice;

    /// <summary>
    /// Gets whether a connection attempt is running.
    /// </summary>
    public bool IsConnecting { get; private set; }

    /// <summary>
    /// Gets or sets whether a newly attached device is connected automatically. Only enabled while
    /// the measurement page is open; on the start page the user chooses the device.
    /// </summary>
    public bool AutoConnect { get; set; }

    /// <summary>
    /// Raised after the current device has changed (connected, replaced, disconnected or lost).
    /// </summary>
    public event Action? CurrentDeviceChanged;

    /// <summary>
    /// Raised when the connected device has disappeared. The argument is the device name.
    /// </summary>
    public event Action<string>? DeviceLost;

    /// <summary>
    /// Raised when an automatic connection attempt starts. The argument is the device name.
    /// </summary>
    public event Action<string>? AutoConnectStarted;

    /// <summary>
    /// Raised when an automatic connection attempt has finished, with its result and the
    /// exception if it failed.
    /// </summary>
    public event Action<DeviceConnectResult, Exception?>? AutoConnectFinished;

    /// <summary>
    /// Connects the device at the given index of the current discovery list, initializes it and
    /// starts its data stream. A previously connected device is disconnected first.
    /// </summary>
    public async Task<DeviceConnectResult> Connect(int deviceIndex, CancellationToken ct = default)
    {
        IsConnecting = true;

        try
        {
            await _deviceManager.Connect(deviceIndex, ct);

            IDevice device = _deviceManager.CurrentDevice
                ?? throw new InvalidOperationException("The device manager reported no connected device.");

            await device.Initialize(ct);

            if (!device.IsInitialized)
            {
                return DeviceConnectResult.InitializationFailed;
            }

            device.StartMeasurement();
            return DeviceConnectResult.Ready;
        }
        finally
        {
            IsConnecting = false;

            // Also on failure: the previous device may already be gone, listeners must update.
            CurrentDeviceChanged?.Invoke();
        }
    }

    /// <summary>
    /// Searches for devices and connects if exactly one supported device is found.
    /// </summary>
    public async Task<DeviceConnectResult> ConnectSingle(CancellationToken ct = default)
    {
        IReadOnlyList<DeviceDescriptor> devices = await Task.Run(_deviceManager.ListDevices, ct);

        return devices.Count switch
        {
            0 => DeviceConnectResult.NoDeviceFound,
            1 => await Connect(0, ct),
            _ => DeviceConnectResult.SeveralDevicesFound
        };
    }

    private void OnCurrentDeviceLost(string deviceName)
    {
        // Comes from a background thread; the app may only be updated on the UI thread.
        MainThread.BeginInvokeOnMainThread(() =>
        {
            DeviceLost?.Invoke(deviceName);
            CurrentDeviceChanged?.Invoke();
        });
    }

    private void OnDevicesChanged(IReadOnlyList<DeviceDescriptor> devices)
    {
        if (devices.Count != 1)
        {
            return;
        }

        string deviceName = devices[0].Name;
        MainThread.BeginInvokeOnMainThread(async () => await TryAutoConnect(deviceName));
    }

    /// <summary>
    /// Connects the single attached device, if automatic connection is enabled and no device is
    /// connected or being connected. Never throws: the result is reported through an event.
    /// </summary>
    private async Task TryAutoConnect(string deviceName)
    {
        if (!AutoConnect || IsConnecting || CurrentDevice is not null)
        {
            return;
        }

        AutoConnectStarted?.Invoke(deviceName);

        DeviceConnectResult result;
        Exception? error = null;

        try
        {
            result = await Connect(0);
        }
        catch (Exception ex)
        {
            result = DeviceConnectResult.Failed;
            error = ex;
        }

        AutoConnectFinished?.Invoke(result, error);
    }
}