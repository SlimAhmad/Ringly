using Android.Content;
using Android.Media;

namespace Ringly.Client.Platforms.Android;

// Compiled into both Ringly.Client.Maui and Ringly.Client.Avalonia.
internal class AndroidCallAudio
{
    private readonly AudioManager audioManager;

    public AndroidCallAudio() =>
        this.audioManager =
            (AudioManager)global::Android.App.Application.Context.GetSystemService(Context.AudioService)!;

    // Tells Android that this is a call: sound goes to the earpiece or headset, the volume keys
    // change the call's volume, and other apps' sound makes way.
    public void Start() =>
        this.audioManager.Mode = Mode.InCommunication;

    public void Stop()
    {
        this.SetLoudspeaker(isOn: false);
        this.audioManager.Mode = Mode.Normal;
    }

    public void SetLoudspeaker(bool isOn)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(31))
        {
            this.audioManager.SpeakerphoneOn = isOn;

            return;
        }

        if (!isOn)
        {
            this.audioManager.ClearCommunicationDevice();

            return;
        }

        AudioDeviceInfo? loudspeaker = this.audioManager.AvailableCommunicationDevices
            .FirstOrDefault(device => device.Type is AudioDeviceType.BuiltinSpeaker);

        if (loudspeaker is null || !this.audioManager.SetCommunicationDevice(loudspeaker))
        {
            throw new InvalidOperationException("This device has no loudspeaker to switch to.");
        }
    }
}
