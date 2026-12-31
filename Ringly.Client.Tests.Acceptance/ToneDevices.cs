using Ringly.Client.Audio;

namespace Ringly.Client.Tests.Acceptance;

// Stands in for a person: the microphone hears a steady tone, and what the speaker plays is kept.
internal class ToneDevices : IAudioDevices
{
    private readonly double frequency;
    private readonly List<float> heardSamples = [];
    private int heardSampleRate;

    public ToneDevices(double frequency) =>
        this.frequency = frequency;

    public bool IsMicrophoneOpen { get; private set; }
    public bool IsSpeakerOpen { get; private set; }

    public IDisposable OpenMicrophone(int sampleRate, MicrophoneCallback onSamples)
    {
        this.IsMicrophoneOpen = true;
        long position = 0;

        return new Device(
            sampleRate,
            samples =>
            {
                for (int index = 0; index < samples.Length; index++)
                {
                    samples[index] =
                        0.5f * (float)Math.Sin(2 * Math.PI * this.frequency * position++ / sampleRate);
                }

                onSamples(samples);
            },
            onClosed: () => this.IsMicrophoneOpen = false);
    }

    public IDisposable OpenSpeaker(int sampleRate, SpeakerCallback fillSamples, bool isRingtone = false)
    {
        this.IsSpeakerOpen = true;
        this.heardSampleRate = sampleRate;

        return new Device(
            sampleRate,
            samples =>
            {
                fillSamples(samples);

                lock (this.heardSamples)
                {
                    this.heardSamples.AddRange(samples);
                }
            },
            onClosed: () => this.IsSpeakerOpen = false);
    }

    public void Forget()
    {
        lock (this.heardSamples)
        {
            this.heardSamples.Clear();
        }
    }

    // How much of the last half second is this tone: 0 for none of it, 1 for nothing else.
    public double MeasureTone(double toneFrequency)
    {
        float[] samples;

        lock (this.heardSamples)
        {
            samples = this.heardSamples.TakeLast(this.heardSampleRate / 2).ToArray();
        }

        double energy = samples.Sum(sample => (double)sample * sample);

        if (samples.Length == 0 || energy / samples.Length < 0.0001)
        {
            return 0;
        }

        double sine = 0;
        double cosine = 0;

        for (int index = 0; index < samples.Length; index++)
        {
            double angle = 2 * Math.PI * toneFrequency * index / this.heardSampleRate;
            sine += samples[index] * Math.Sin(angle);
            cosine += samples[index] * Math.Cos(angle);
        }

        return 2 * ((sine * sine) + (cosine * cosine)) / (samples.Length * energy);
    }

    public void Dispose()
    {
    }

    private delegate void Processor(Span<float> samples);

    private class Device : IDisposable
    {
        private readonly Timer timer;
        private readonly Action onClosed;

        public Device(int sampleRate, Processor processSamples, Action onClosed)
        {
            this.onClosed = onClosed;
            var startedDate = DateTimeOffset.UtcNow;
            long framesDone = 0;
            var processingLock = new Lock();

            // Timers run late, so each tick catches up to where the clock says the sound should be.
            this.timer = new Timer(
                _ =>
                {
                    lock (processingLock)
                    {
                        while (framesDone * 10 < (DateTimeOffset.UtcNow - startedDate).TotalMilliseconds)
                        {
                            framesDone++;
                            processSamples(new float[sampleRate / 100]);
                        }
                    }
                },
                state: null,
                dueTime: 0,
                period: 10);
        }

        public void Dispose()
        {
            this.timer.Dispose();
            this.onClosed();
        }
    }
}
