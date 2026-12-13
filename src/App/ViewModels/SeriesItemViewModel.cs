using App.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace App.ViewModels;

/// <summary>
/// One row in the data manager: a series plus the changes made in the dialog (selection, name,
/// visibility). Name and visibility are only written to the series by <see cref="Apply"/>, so the
/// dialog can be cancelled.
/// </summary>
public sealed partial class SeriesItemViewModel(MeasurementSeries series) : ObservableObject
{
    public MeasurementSeries Series { get; } = series ?? throw new ArgumentNullException(nameof(series));

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    /// <summary>
    /// Gets or sets the name in the entry field. It is applied to the series by <see cref="CommitName"/>. 
    /// </summary>
    [ObservableProperty]
    public partial string EditableName { get; set; } = series.Name;

    /// <summary>
    /// Gets or sets whether the series will be shown in the chart.
    /// </summary>
    [ObservableProperty]
    public partial bool IsVisible { get; set; } = series.IsVisible;

    /// <summary>
    /// Rejects an empty name by restoring the series' current name. Called when editing finishes.
    /// </summary>
    public void ValidateName()
    {
        string name = EditableName.Trim();

        EditableName = name.Length == 0 ? Series.Name : name;
    }

    /// <summary>
    /// Writes the changes made in the dialog to the series.
    /// </summary>
    public void Apply()
    {
        ValidateName();

        Series.Name = EditableName;
        Series.IsVisible = IsVisible;
    }

    /// <summary>
    /// Shows or hides the series in the chart. The table always shows all series.
    /// </summary>
    [RelayCommand]
    private void ToggleVisibility()
    {
        IsVisible = !IsVisible;
    }

}