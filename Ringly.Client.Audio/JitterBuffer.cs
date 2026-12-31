namespace Ringly.Client.Audio;

// Sound arrives from the network in uneven bursts and leaves for the speaker at a steady pace. This
// holds a little of it back to bridge the gaps, and drops the oldest when too much piles up, so
// that a slow network doesn't leave the call lagging behind for good.
internal class JitterBuffer
{
    private readonly Lock bufferLock;
    private readonly float[] samples;
    private readonly int prefillCount;
    private int readIndex;
    private int count;
    private bool isPlaying;

    public JitterBuffer(int sampleRate, int prefillMilliseconds = 60, int maximumMilliseconds = 240)
    {
        this.bufferLock = new Lock();
        this.samples = new float[sampleRate * maximumMilliseconds / 1000];
        this.prefillCount = sampleRate * prefillMilliseconds / 1000;
    }

    public void Write(ReadOnlySpan<short> newSamples)
    {
        lock (this.bufferLock)
        {
            foreach (short sample in newSamples)
            {
                if (this.count == this.samples.Length)
                {
                    this.readIndex = (this.readIndex + 1) % this.samples.Length;
                    this.count--;
                }

                this.samples[(this.readIndex + this.count) % this.samples.Length] = sample / 32768f;
                this.count++;
            }
        }
    }

    // Fills the whole span, with silence where there is no sound.
    public void Read(Span<float> output)
    {
        lock (this.bufferLock)
        {
            this.isPlaying = this.isPlaying ? this.count > 0 : this.count >= this.prefillCount;
            int available = this.isPlaying ? Math.Min(this.count, output.Length) : 0;

            for (int index = 0; index < available; index++)
            {
                output[index] = this.samples[this.readIndex];
                this.readIndex = (this.readIndex + 1) % this.samples.Length;
            }

            this.count -= available;
            output[available..].Clear();
        }
    }
}
