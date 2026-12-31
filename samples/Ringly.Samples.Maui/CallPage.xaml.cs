using Ringly.Client;

namespace Ringly.Samples.Maui;

public partial class CallPage : ContentPage
{
    private readonly IRinglyPhone phone;
    private readonly IDispatcherTimer durationTimer;

    public CallPage(IRinglyPhone phone, IServiceProvider services)
    {
        InitializeComponent();
        this.phone = phone;
        this.BindingContext = phone;
        phone.PropertyChanged += (_, _) => this.ShowPhone();
        this.durationTimer = this.Dispatcher.CreateTimer();
        this.durationTimer.Interval = TimeSpan.FromSeconds(0.5);
        this.durationTimer.Tick += (_, _) => this.ShowDuration();
        this.durationTimer.Start();
        this.ConnectVideo(services);
        this.ShowPhone();
    }

    // A call that can't be made isn't an exception: the phone says why in ErrorMessage.
    private async void OnSignInClicked(object? sender, EventArgs eventArgs) =>
        await this.phone.SignInAsync(this.ExtensionEntry.Text ?? string.Empty, this.PasswordEntry.Text ?? string.Empty);

    private async void OnSignOutClicked(object? sender, EventArgs eventArgs) =>
        await this.phone.SignOutAsync();

    private async void OnCallClicked(object? sender, EventArgs eventArgs) =>
        await this.phone.CallAsync(this.CallEntry.Text ?? string.Empty);

    private async void OnVideoCallClicked(object? sender, EventArgs eventArgs)
    {
        await RequestCameraAsync();
        await this.phone.CallAsync(this.CallEntry.Text ?? string.Empty, includeVideo: true);
    }

    private async void OnAnswerClicked(object? sender, EventArgs eventArgs)
    {
        if (this.phone.IncludesVideo)
        {
            await RequestCameraAsync();
        }

        await this.phone.AnswerAsync();
    }

    private async void OnHangUpClicked(object? sender, EventArgs eventArgs) =>
        await this.phone.HangUpAsync();

    private async void OnMuteClicked(object? sender, EventArgs eventArgs) =>
        await this.phone.SetMutedAsync(!this.phone.IsMuted);

    private async void OnLoudspeakerClicked(object? sender, EventArgs eventArgs) =>
        await this.phone.SetLoudspeakerAsync(!this.phone.IsLoudspeakerOn);

    private async void OnVideoClicked(object? sender, EventArgs eventArgs) =>
        await this.phone.SetVideoMutedAsync(!this.phone.IsVideoMuted);

    private void ShowPhone()
    {
        this.MuteButton.Text = this.phone.IsMuted ? "Unmute" : "Mute";
        this.LoudspeakerButton.Text = this.phone.IsLoudspeakerOn ? "Speaker off" : "Speaker";
        this.VideoButton.Text = this.phone.IsVideoMuted ? "Start video" : "Stop video";

        this.HangUpButton.Text = this.phone.State switch
        {
            PhoneState.Ringing => "Decline",
            PhoneState.Calling => "Cancel",
            _ => "Hang up"
        };

        this.ShowVideo();
    }

    private void ShowDuration()
    {
        TimeSpan? duration = DateTimeOffset.UtcNow - this.phone.AnsweredDate;
        this.DurationLabel.Text = duration?.ToString(@"mm\:ss");
    }
}
