namespace Ringly.Client.Blazor;

internal class BrowserRingtonePlayer : IRingtonePlayer
{
    private readonly BrowserPhone browserPhone;

    public BrowserRingtonePlayer(BrowserPhone browserPhone) =>
        this.browserPhone = browserPhone;

    public ValueTask PlayIncomingAsync() =>
        this.browserPhone.InvokeAsync("playRingtone", true);

    public ValueTask PlayOutgoingAsync() =>
        this.browserPhone.InvokeAsync("playRingtone", false);

    public ValueTask StopAsync() =>
        this.browserPhone.InvokeAsync("stopRingtone");
}
