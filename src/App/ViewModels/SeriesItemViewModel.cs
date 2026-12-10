using App.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace App.ViewModels;

/// <summary>
/// One row in the data manager: a series plus its selection state, which only exists inside the dialog.
/// </summary>
public sealed partial class SeriesItemViewModel(MeasurementSeries series) : ObservableObject
{
    public MeasurementSeries Series { get;} = series ?? throw new ArgumentNullException(nameof(series));

    [ObservableProperty]
    public partial bool IsSelected { get; set;}
}