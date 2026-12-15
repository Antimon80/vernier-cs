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
    NoDeviceFound,
    SeveralDevicesFound
}

/// <summary>
/// Connects, initializes and starts devices for the whole app, and tells listeners when the
/// current device has changed. Used by the start page and the measurement page.
/// </summary>
public sealed class DeviceConnection(DeviceManager deviceManager)
{
    public IDevice? CurrentDevice => deviceManager.CurrentDevice;

    /// <summary>
    /// Raised after the current device has changed (connected, replaced or disconnected).
    /// Raised on the thread that called the connecting method, i.e. the UI thread.
    /// </summary>
    public event Action? CurrentDeviceChanged;

    /// <summary>
    /// Connects the device at the given index of the current discovery list, initializes it and
    /// starts its data stream. A previously connected device is disconnected first.
    /// </summary>
    public async Task<DeviceConnectResult> Connect(int deviceIndex, CancellationToken ct = default)
    {
        try
        {
            await deviceManager.Connect(deviceIndex, ct);

            IDevice device = deviceManager.CurrentDevice ?? throw new InvalidOperationException("The device manager reported no connected device.");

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
            CurrentDeviceChanged?.Invoke();
        }
    }

    /// <summary>
    /// Searches for devices and connects if exactly one supported device is found.
    /// </summary>
    public async Task<DeviceConnectResult> ConnectSingle(CancellationToken ct = default)
    {
        IReadOnlyList<DeviceDescriptor> devices = await Task.Run(deviceManager.ListDevices, ct);

        return devices.Count switch
        {
            0 => DeviceConnectResult.NoDeviceFound,
            1 => await Connect(0, ct),
            _ => DeviceConnectResult.SeveralDevicesFound
        };
    }
}