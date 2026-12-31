using Microsoft.Maui.ApplicationModel;
#if ANDROID
using Ringly.Client.Platforms.Android;
#endif

namespace Ringly.Client.Maui;

public class MauiPhonePlatform : IPhonePlatform
{
#if ANDROID
    private readonly AndroidCallAudio callAudio = new();

    public bool HasLoudspeaker => true;
#else
    public bool HasLoudspeaker => false;
#endif

    public void Dispatch(Action update) =>
        MainThread.BeginInvokeOnMainThread(update);

    public async ValueTask<bool> RequestMicrophoneAsync()
    {
        PermissionStatus status = await MainThread.InvokeOnMainThreadAsync(
            Permissions.RequestAsync<Permissions.Microphone>);

        return status is PermissionStatus.Granted;
    }

    public ValueTask StartCallAudioAsync()
    {
#if ANDROID
        this.callAudio.Start();
#endif

        return ValueTask.CompletedTask;
    }

    public ValueTask StopCallAudioAsync()
    {
#if ANDROID
        this.callAudio.Stop();
#endif

        return ValueTask.CompletedTask;
    }

    public ValueTask SetLoudspeakerAsync(bool isOn)
    {
#if ANDROID
        this.callAudio.SetLoudspeaker(isOn);
#endif

        return ValueTask.CompletedTask;
    }
}
