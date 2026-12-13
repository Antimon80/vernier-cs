using App.Resources.Strings;

namespace App.Views;

/// <summary>
/// Shows a message in the app's dialog style: an error or a notice, optionally with technical
/// details that the user can expand and copy (e.g. to send them along with a problem report).
/// </summary>
public partial class MessageDialog : ContentPage
{
    private readonly TaskCompletionSource _closed = new();
    private bool _closing;

    public MessageDialog(string title, string message, string? details = null)
    {
        InitializeComponent();

        TitleLabel.Text = title;
        MessageLabel.Text = message;
        DetailsLabel.Text = details;

        bool hasDetails = !string.IsNullOrWhiteSpace(details);
        DetailsLink.IsVisible = hasDetails;
        CopyButton.IsVisible = hasDetails;
        DetailsLink.Text = AppResources.Dialog_ShowDetails;
    }

    /// <summary>
    /// Completes when the dialog has been closed.
    /// </summary>
    public Task Closed => _closed.Task;

    private void DetailsTapped(object? sender, TappedEventArgs e)
    {
        DetailsBox.IsVisible = !DetailsBox.IsVisible;
        DetailsLink.Text = DetailsBox.IsVisible ? AppResources.Dialog_HideDetails : AppResources.Dialog_ShowDetails;
    }

    private async void CopyClicked(object? sender, EventArgs e)
    {
        await Clipboard.Default.SetTextAsync($"{TitleLabel.Text}\n{MessageLabel.Text}\n\n{DetailsLabel.Text}");
    }

    private async void OkClicked(object? sender, EventArgs e)
    {
        if (_closing)
        {
            return;
        }

        _closing = true;

        await Navigation.PopModalAsync();
        _closed.TrySetResult();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        if (!_closing)
        {
            _closed.TrySetResult();
        }
    }
}