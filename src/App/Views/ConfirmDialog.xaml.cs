namespace App.Views;

public partial class ConfirmDialog : ContentPage
{
    private readonly TaskCompletionSource<bool> _result = new();
    private bool _closing;

    /// <summary>
    /// A simple yes/no dialog in the app's dialog style.
    /// </summary>
    public ConfirmDialog(string title, string message, string acceptText)
    {
        InitializeComponent();

        TitleLabel.Text = title;
        MessageLabel.Text = message;
        AcceptButton.Text = acceptText;
    }

    /// <summary>
    /// Completes with <see langword="true"/> if the user accepted, otherwise <see langword="false"/>. 
    /// </summary>
    public Task<bool> Result => _result.Task;

    private async void AcceptClicked(object? sender, EventArgs e) => await Close(true);
    private async void CancelClicked(object? sender, EventArgs e) => await Close(false);

    private async Task Close(bool accepted)
    {
        if (_closing)
        {
            return;
        }

        _closing = true;

        await Navigation.PopModalAsync();
        _result.TrySetResult(accepted);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        if (!_closing)
        {
            _result.TrySetResult(false);
        }
    }
}