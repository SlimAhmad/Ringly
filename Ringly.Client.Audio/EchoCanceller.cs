using SoundFlow.Extensions.WebRtc.Apm;

namespace Ringly.Client.Audio;

// WebRTC's audio processing, the same as in browsers. It works on frames of exactly 10 ms. Android
// has its own, so it isn't part of that build.
internal class EchoCanceller : IEchoCanceller
{
    // Roughly how long sound takes from the speaker's queue back to the microphone. It is a
    // starting point: the canceller measures the real delay itself.
    private const int StartingDelayMilliseconds = 60;

    private readonly Lock processingLock;
    private readonly AudioProcessingModule audioProcessingModule;
    private readonly ApmConfig configuration;
    private readonly StreamConfig streamConfiguration;
    private readonly float[][] microphoneFrame;
    private readonly float[][] speakerFrame;
    private readonly float[][] speakerOutput;
    private int speakerCount;
    private bool isDisposed;

    public EchoCanceller(int sampleRate, bool usesMobileMode)
    {
        this.processingLock = new Lock();
        this.FrameSize = sampleRate / 100;
        this.microphoneFrame = [new float[this.FrameSize]];
        this.speakerFrame = [new float[this.FrameSize]];
        this.speakerOutput = [new float[this.FrameSize]];
        this.audioProcessingModule = new AudioProcessingModule();
        this.configuration = new ApmConfig();
        this.configuration.SetEchoCanceller(true, usesMobileMode);
        this.configuration.SetNoiseSuppression(true, NoiseSuppressionLevel.Moderate);
        this.configuration.SetHighPassFilter(true);
        this.streamConfiguration = new StreamConfig(sampleRate, 1);

        ThrowOnError(this.audioProcessingModule.ApplyConfig(this.configuration));
        ThrowOnError(this.audioProcessingModule.Initialize());
    }

    public int FrameSize { get; }

    // What is about to be played.
    public void HearSpeaker(ReadOnlySpan<float> samples)
    {
        lock (this.processingLock)
        {
            if (this.isDisposed)
            {
                return;
            }

            foreach (float sample in samples)
            {
                this.speakerFrame[0][this.speakerCount++] = sample;

                if (this.speakerCount == this.FrameSize)
                {
                    this.speakerCount = 0;

                    this.audioProcessingModule.ProcessReverseStream(
                        this.speakerFrame, this.streamConfiguration, this.streamConfiguration, this.speakerOutput);
                }
            }
        }
    }

    // Cleans one frame from the microphone in place.
    public void CleanMicrophone(Span<float> frame)
    {
        lock (this.processingLock)
        {
            if (this.isDisposed)
            {
                return;
            }

            frame.CopyTo(this.microphoneFrame[0]);
            this.audioProcessingModule.SetStreamDelayMs(StartingDelayMilliseconds);

            ApmError error = this.audioProcessingModule.ProcessStream(
                this.microphoneFrame, this.streamConfiguration, this.streamConfiguration, this.microphoneFrame);

            if (error is ApmError.NoError)
            {
                this.microphoneFrame[0].CopyTo(frame);
            }
        }
    }

    public void Dispose()
    {
        lock (this.processingLock)
        {
            if (this.isDisposed)
            {
                return;
            }

            this.isDisposed = true;
            this.streamConfiguration.Dispose();
            this.configuration.Dispose();
            this.audioProcessingModule.Dispose();
        }
    }

    private static void ThrowOnError(ApmError error)
    {
        if (error is not ApmError.NoError)
        {
            throw new InvalidOperationException($"Echo cancelling can't start: {error}.");
        }
    }
}
