using App.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace App.ViewModels;

/// <summary>
/// One row in the data manager: a series plus its selection state, which only exists inside the dialog.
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
    /// Applies the edited name to the series. An empty name is rejected and the old name restored.
    /// </summary>
    public void CommitName()
    {
        string name = EditableName.Trim();

        if (name.Length == 0)
        {
            EditableName = Series.Name;
            return;
        }

        Series.Name = name;
        EditableName = name;
    }

    /// <summary>
    /// Shows or hides the series in the chart. The table always shows all series.
    /// </summary>
    [RelayCommand]
    private void ToggleVisibility()
    {
        Series.IsVisible = !Series.IsVisible;
    }

}