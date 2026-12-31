using Avalonia.Threading;
#if ANDROID
using Ringly.Client.Platforms.Android;
#endif

namespace Ringly.Client.Avalonia;

public class AvaloniaPhonePlatform : IPhonePlatform
{
    private readonly Func<Task<bool>>? requestMicrophoneAsync;

    public AvaloniaPhonePlatform(Func<Task<bool>>? requestMicrophoneAsync = null) =>
        this.requestMicrophoneAsync = requestMicrophoneAsync;

#if ANDROID
    private readonly AndroidCallAudio callAudio = new();

    public bool HasLoudspeaker => true;
#else
    public bool HasLoudspeaker => false;
#endif

    public void Dispatch(Action update)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            update();
        }
        else
        {
            Dispatcher.UIThread.Post(update);
        }
    }

    public async ValueTask<bool> RequestMicrophoneAsync()
    {
        if (this.requestMicrophoneAsync is not null)
        {
            return await this.requestMicrophoneAsync();
        }

#if ANDROID
        // Avalonia can't ask, as only the app's own activity hears the answer.
        return global::Android.App.Application.Context.CheckSelfPermission(
            global::Android.Manifest.Permission.RecordAudio) is global::Android.Content.PM.Permission.Granted;
#else
        return true;
#endif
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
