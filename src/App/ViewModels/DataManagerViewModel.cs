using System.Collections.ObjectModel;
using App.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace App.ViewModels;

/// <summary>
/// View model of the data manager dialog. Lists the frozen series and keeps the dialog's selection.
/// Changes to a series (name, visibility) take effect immediately; there is nothing to apply on close.
/// </summary>
public sealed partial class DataManagerViewModel : ObservableObject
{
    private readonly MeasurementDataSet _data;

    public DataManagerViewModel(MeasurementDataSet data, bool selectAll = false)
    {
        _data = data ?? throw new ArgumentNullException(nameof(data));

        for (int i = _data.Series.Count - 1; i >= 0; i--)
        {
            Items.Add(new SeriesItemViewModel(_data.Series[i]) { IsSelected = selectAll });
        }
    }

    public ObservableCollection<SeriesItemViewModel> Items { get; } = [];
}