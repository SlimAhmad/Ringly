namespace Ringly.Client;

public class DefaultPhonePlatform : IPhonePlatform
{
    public bool HasLoudspeaker => false;

    public void Dispatch(Action update) => update();

    public ValueTask<bool> RequestMicrophoneAsync() => ValueTask.FromResult(true);
    public ValueTask StartCallAudioAsync() => ValueTask.CompletedTask;
    public ValueTask StopCallAudioAsync() => ValueTask.CompletedTask;
    public ValueTask SetLoudspeakerAsync(bool isOn) => ValueTask.CompletedTask;
}
