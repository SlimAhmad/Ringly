namespace Ringly.Client;

// What a phone needs from the app framework it runs in. Ringly.Client.Maui and
// Ringly.Client.Avalonia each bring one; without either, DefaultPhonePlatform does nothing special.
public interface IPhonePlatform
{
    // Runs an update where the user interface may be changed.
    void Dispatch(Action update);

    // False when the person refuses the microphone.
    ValueTask<bool> RequestMicrophoneAsync();

    ValueTask StartCallAudioAsync();
    ValueTask StopCallAudioAsync();

    // Whether calls can move between a loudspeaker and an earpiece, as on a mobile phone.
    bool HasLoudspeaker { get; }
    ValueTask SetLoudspeakerAsync(bool isOn);
}
