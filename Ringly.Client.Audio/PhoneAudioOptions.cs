namespace Ringly.Client.Audio;

public class PhoneAudioOptions
{
    // Removes the other person's voice from the microphone, so that they don't hear themselves when
    // this side uses a loudspeaker. Also reduces background noise.
    public bool EchoCancelling { get; set; } = true;
}
