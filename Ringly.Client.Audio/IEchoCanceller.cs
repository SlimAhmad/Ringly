namespace Ringly.Client.Audio;

internal interface IEchoCanceller : IDisposable
{
    int FrameSize { get; }

    // What is about to be played.
    void HearSpeaker(ReadOnlySpan<float> samples);

    // Cleans one frame from the microphone in place.
    void CleanMicrophone(Span<float> frame);
}
