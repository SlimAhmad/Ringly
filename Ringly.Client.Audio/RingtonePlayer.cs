namespace Ringly.Client.Audio;

// Generated rather than recorded, so there is no sound file to ship or license.
public class RingtonePlayer : IRingtonePlayer, IDisposable
{
    private const int SampleRate = 48000;
    private const float IncomingVolume = 0.3f;
    private const float OutgoingVolume = 0.1f;

    private readonly IAudioDevices audioDevices;
    private readonly Lock playerLock;
    private IDisposable? speaker;

    public RingtonePlayer()
        : this(new SoundFlowDevices())
    {
    }

    internal RingtonePlayer(IAudioDevices audioDevices)
    {
        this.audioDevices = audioDevices;
        this.playerLock = new Lock();
    }

    // Two short warbles, then a pause.
    public ValueTask PlayIncomingAsync() =>
        this.PlayAsync(isRingtone: true, CreateIncomingSample);

    // One long tone, then a pause.
    public ValueTask PlayOutgoingAsync() =>
        this.PlayAsync(isRingtone: false, CreateOutgoingSample);

    public ValueTask StopAsync() =>
        new(Task.Run(this.Stop));

    public void Dispose()
    {
        this.Stop();
        this.audioDevices.Dispose();
    }

    private ValueTask PlayAsync(bool isRingtone, Func<double, float> createSample) =>
        new(Task.Run(() =>
        {
            lock (this.playerLock)
            {
                this.speaker?.Dispose();
                this.speaker = null;
                long position = 0;

                this.speaker = this.audioDevices.OpenSpeaker(
                    SampleRate,
                    samples =>
                    {
                        for (int index = 0; index < samples.Length; index++)
                        {
                            samples[index] = createSample((double)position++ / SampleRate);
                        }
                    },
                    isRingtone);
            }
        }));

    private void Stop()
    {
        lock (this.playerLock)
        {
            this.speaker?.Dispose();
            this.speaker = null;
        }
    }

    private static float CreateIncomingSample(double seconds)
    {
        double position = seconds % 3;
        bool isSounding = position is < 0.4 or (>= 0.6 and < 1.0);

        // Switching between two notes 20 times a second is what makes it sound like a phone.
        double frequency = (int)(position * 20) % 2 == 0 ? 880 : 1108;

        return isSounding ? IncomingVolume * (float)Math.Sin(2 * Math.PI * frequency * position) : 0;
    }

    private static float CreateOutgoingSample(double seconds)
    {
        double position = seconds % 5;

        return position < 1 ? OutgoingVolume * (float)Math.Sin(2 * Math.PI * 425 * position) : 0;
    }
}
