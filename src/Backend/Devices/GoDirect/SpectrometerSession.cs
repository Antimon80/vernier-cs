using Backend.Measurements;
using Backend.Util;
using Microsoft.Extensions.Logging;

namespace Backend.Devices.GoDirect;

/// <summary>
/// Holds the mutable state and measurement results of the current
/// spectrometer session.
///
/// The session contains:
/// - current device and measurement settings,
/// - calibration references,
/// - readiness and calibration state,
/// - the latest processed live spectrum,
/// - processed spectra captured for comparison, overlay or export.
/// </summary>
public sealed class SpectrometerSession(ILogger<SpectrometerSession>? log = null)
{
    private readonly ILogger<SpectrometerSession>? _log = log;
    private readonly Lock _spectrumLock = new();

    private Spectrum? _currentSpectrum;

    private readonly List<DiagnosticEntry> _diagnostics = [];

    /// <summary>
    /// Current device integration time in milliseconds (as last echoed/applied by the device).
    /// Changing this typically invalidates calibration references.
    /// </summary>
    public int IntegrationTime { get; set; }

    /// <summary>
    /// Current operating mode (raw counts, intensity, transmission, absorbance, fluorescence, ...).
    /// </summary>
    public OperatingMode Mode { get; set; } = OperatingMode.RawCounts;

    /// <summary>
    /// Averaged dark reference spectrum used for dark-count correction.
    /// The array contains full-sensor raw CCD counts.
    /// </summary>
    public ushort[]? DarkCounts { get; set; }

    /// <summary>
    /// Averaged blank reference spectrum used for transmission and
    /// absorbance calculations.
    /// The array contains full-sensor raw CCD counts.
    /// </summary>
    public ushort[]? BlankCounts { get; set; }

    /// <summary>
    /// True if the session is in a usable state (initialization succeeded).
    /// </summary>
    public bool IsInitialized { get; internal set; }

    /// <summary>
    /// True if blank/dark references are available and consistent with the current integration time.
    /// </summary>
    public bool IsCalibrated { get; internal set; }

    public bool WhiteLampIsOn { get; internal set; }
    public bool? WhiteLampCheckPassed { get; internal set; }
    public TimeSpan WhiteLampWarmupRequired { get; internal set; } = TimeSpan.FromMinutes(5);
    public TimeSpan WhiteLampWarmupElapsed { get; internal set; }
    public TimeSpan WhiteLampWarmupRemaining
    {
        get
        {
            TimeSpan remaining = WhiteLampWarmupRequired - WhiteLampWarmupElapsed;
            return remaining <= TimeSpan.Zero ? TimeSpan.Zero : remaining;
        }
    }

    public bool IsWhiteLampWarmedUp => WhiteLampWarmupRemaining == TimeSpan.Zero;

    public ushort? ModelCode { get; internal set; }
    public List<DiagnosticEntry> Diagnostics => _diagnostics;

    /// <summary>
    /// Latest fully processed live spectrum.
    ///
    /// A defensive copy is returned so callers cannot mutate the
    /// spectrum stored by this session.
    /// </summary>
    public Spectrum? CurrentSpectrum
    {
        get
        {
            lock (_spectrumLock)
            {
                return _currentSpectrum is null ? null : CopySpectrum(_currentSpectrum);
            }
        }
    }

    /// <summary>
    /// Raised whenever a new processed live spectrum is stored.
    /// </summary>
    public event Action<Spectrum>? CurrentSpectrumChanged;

    /// <summary>
    /// Raised whenever session state other than the current spectrum changes.
    /// Examples: initialization, calibration, lamp state, warmup, mode,
    /// integration time.
    /// </summary>
    public event Action? StateChanged;

    /// <summary>
    /// Stores a newly processed live spectrum in the session.
    ///
    /// This method is intended to be called by SpectrumProcessor.
    /// </summary>
    internal void UpdateCurrentSpectrum(Spectrum spectrum)
    {
        ArgumentNullException.ThrowIfNull(spectrum);

        Spectrum storedSpectrum = CopySpectrum(spectrum);
        Spectrum eventSpectrum;

        lock (_spectrumLock)
        {
            _currentSpectrum = storedSpectrum;
            eventSpectrum = CopySpectrum(storedSpectrum);
        }

        CurrentSpectrumChanged?.Invoke(eventSpectrum);
    }

    internal void RaiseStateChanged()
    {
        StateChanged?.Invoke();
    }

    /// <summary>
    /// Clears the current live spectrum without deleting captured spectra.
    /// </summary>
    internal void ClearCurrentSpectrum()
    {
        lock (_spectrumLock)
        {
            _currentSpectrum = null;
        }
    }

    /// <summary>
    /// Gets copies of all processed spectra captured during this session.
    /// Changes made to the returned collection or its spectra do not affect
    /// the data stored in the session.
    /// </summary>
    private static Spectrum CopySpectrum(Spectrum spectrum)
    {
        return spectrum with
        {
            WavelengthNm = (double[])spectrum.WavelengthNm.Clone(),
            YAxis = (double[])spectrum.YAxis.Clone()
        };
    }
}