using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Ringly.Client;

namespace Ringly.Samples.Avalonia;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer durationTimer;

    public MainWindow()
    {
        InitializeComponent();
        this.durationTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(0.5) };
        this.durationTimer.Tick += (_, _) => this.ShowDuration();
        this.durationTimer.Start();

        foreach (char digit in "123456789*0#")
        {
            var key = new Button { Content = digit.ToString() };
            key.Click += async (_, _) => await this.Phone.SendDigitsAsync(digit.ToString());
            this.Keypad.Children.Add(key);
        }
    }

    private IRinglyPhone Phone => (IRinglyPhone)this.DataContext!;

    protected override void OnClosed(EventArgs eventArgs)
    {
        this.durationTimer.Stop();
        base.OnClosed(eventArgs);
    }

    // A call that can't be made isn't an exception: the phone says why in ErrorMessage.
    private async void OnSignInClicked(object? sender, RoutedEventArgs eventArgs) =>
        await this.Phone.SignInAsync(this.ExtensionBox.Text ?? string.Empty, this.PasswordBox.Text ?? string.Empty);

    private async void OnSignOutClicked(object? sender, RoutedEventArgs eventArgs) =>
        await this.Phone.SignOutAsync();

    private async void OnCallClicked(object? sender, RoutedEventArgs eventArgs) =>
        await this.Phone.CallAsync(this.CallBox.Text ?? string.Empty);

    private async void OnAnswerClicked(object? sender, RoutedEventArgs eventArgs) =>
        await this.Phone.AnswerAsync();

    private async void OnHangUpClicked(object? sender, RoutedEventArgs eventArgs) =>
        await this.Phone.HangUpAsync();

    private async void OnMuteClicked(object? sender, RoutedEventArgs eventArgs) =>
        await this.Phone.SetMutedAsync(!this.Phone.IsMuted);

    private void ShowDuration()
    {
        TimeSpan? duration = DateTimeOffset.UtcNow - (this.DataContext as IRinglyPhone)?.AnsweredDate;
        this.DurationText.Text = duration?.ToString(@"mm\:ss");
    }
}
