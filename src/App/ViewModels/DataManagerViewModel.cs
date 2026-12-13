using System.Collections.ObjectModel;
using System.ComponentModel;
using App.Models;
using App.Resources.Strings;
using App.Util;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace App.ViewModels;

/// <summary>
/// View model of the data manager dialog. Lists the frozen series and keeps the dialog's selection.
/// Changes to a series (name, visibility) take effect immediately; there is nothing to apply on close.
/// </summary>
public sealed partial class DataManagerViewModel : ObservableObject
{
    private readonly MeasurementDataSet _data;
    private readonly Func<IReadOnlyList<MeasurementSeries>, CancellationToken, Task<bool>> _saveSeries;
    private readonly Func<IReadOnlyList<MeasurementSeries>, CancellationToken, Task<bool>> _exportSeries;

    /// <summary>
    /// Prevents <see cref="AllSelected"/> and the item selections from updating each other in a loop. 
    /// </summary>
    private bool _syncingSeletion;

    public DataManagerViewModel(MeasurementDataSet data, Func<IReadOnlyList<MeasurementSeries>, CancellationToken, Task<bool>> saveSeries,
        Func<IReadOnlyList<MeasurementSeries>, CancellationToken, Task<bool>> exportSeries, bool selectAll = false)
    {
        _data = data ?? throw new ArgumentNullException(nameof(data));
        _saveSeries = saveSeries ?? throw new ArgumentNullException(nameof(saveSeries));
        _exportSeries = exportSeries ?? throw new ArgumentNullException(nameof(exportSeries));

        for (int i = _data.Series.Count - 1; i >= 0; i--)
        {
            SeriesItemViewModel item = new(_data.Series[i]) { IsSelected = selectAll };
            item.PropertyChanged += OnItemPropertyChanged;
            Items.Add(item);
        }

        RefreshSelectionState();
    }

    /// <summary>
    /// Asks the user to confirm deleting the given series. Returns <see langword="true"/> to delete.
    /// </summary>
    public event Func<IReadOnlyList<MeasurementSeries>, CancellationToken, Task<bool>>? DeleteConfirmationRequested;

    public ObservableCollection<SeriesItemViewModel> Items { get; } = [];

    public bool HasItems => Items.Count > 0;
    public bool HasSelection => Items.Any(item => item.IsSelected);

    /// <summary>
    /// Gets or sets the "select all" checkbox. Setting it selects or deselects every row;
    /// it is checked automatically when every row is selected.
    /// </summary>
    [ObservableProperty]
    public partial bool AllSelected { get; set; }

    /// <summary>
    /// Writes all changes made in the dialog (names, visibility) to the series.
    /// </summary>
    public void ApplyChanges()
    {
        foreach (SeriesItemViewModel item in Items)
        {
            item.Apply();
        }
    }

    partial void OnAllSelectedChanged(bool value)
    {
        if (_syncingSeletion)
        {
            return;
        }

        _syncingSeletion = true;

        foreach (SeriesItemViewModel item in Items)
        {
            item.IsSelected = value;
        }

        _syncingSeletion = false;

        RefreshSelectionState();
    }

    private void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(SeriesItemViewModel.IsSelected) || _syncingSeletion)
        {
            return;
        }

        RefreshSelectionState();
    }

    /// <summary>
    /// Updates everything that depends on the selection: the "select all" checkbox and the buttons.
    /// </summary>
    private void RefreshSelectionState()
    {
        _syncingSeletion = true;
        AllSelected = HasItems && Items.All(item => item.IsSelected);
        _syncingSeletion = false;

        OnPropertyChanged(nameof(HasSelection));

        SaveSelectedCommand.NotifyCanExecuteChanged();
        ExportSelectedCommand.NotifyCanExecuteChanged();
        DeleteSelectedCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task DeleteSelected(CancellationToken ct)
    {
        List<SeriesItemViewModel> selected = [.. Items.Where(item => item.IsSelected)];

        if (selected.Count == 0)
        {
            return;
        }

        if (DeleteConfirmationRequested is null)
        {
            throw new InvalidOperationException("No delete confirmation is registered.");
        }

        if (!await DeleteConfirmationRequested([.. selected.Select(item => item.Series)], ct))
        {
            return;
        }

        foreach (SeriesItemViewModel item in selected)
        {
            item.PropertyChanged -= OnItemPropertyChanged;
            Items.Remove(item);
            _data.Remove(item.Series);
        }

        OnPropertyChanged(nameof(HasItems));
        RefreshSelectionState();
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task SaveSelected(CancellationToken ct)
    {
        ApplyChanges();

        List<MeasurementSeries> selected = [.. _data.Series.Where(series => Items.Any(item => item.IsSelected && item.Series == series))];

        await _saveSeries(selected, ct);
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task ExportSelected(CancellationToken ct)
    {
        ApplyChanges();

        List<MeasurementSeries> selected = [.. _data.Series.Where(series => Items.Any(item => item.IsSelected && item.Series == series))];

        await _exportSeries(selected, ct);
    }

    [RelayCommand]
    private Task ShowHelp()
    {
        return ViewModelHelpers.ShowNotImplementedAsync(AppResources.App_Help);
    }

}