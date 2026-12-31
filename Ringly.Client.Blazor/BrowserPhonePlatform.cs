namespace Ringly.Client.Blazor;

// The browser picks the speaker itself, so there is no loudspeaker to switch to.
internal class BrowserPhonePlatform : IPhonePlatform
{
    private readonly BrowserPhone browserPhone;

    public BrowserPhonePlatform(BrowserPhone browserPhone) =>
        this.browserPhone = browserPhone;

    public bool HasLoudspeaker => false;

    // Everything already runs where the component does. RinglyPhoneView redraws it.
    public void Dispatch(Action update) =>
        update();

    public ValueTask<bool> RequestMicrophoneAsync() =>
        this.browserPhone.InvokeAsync<bool>("requestMicrophone");

    public ValueTask StartCallAudioAsync() =>
        ValueTask.CompletedTask;

    public ValueTask StopCallAudioAsync() =>
        ValueTask.CompletedTask;

    public ValueTask SetLoudspeakerAsync(bool isOn) =>
        ValueTask.CompletedTask;
}
