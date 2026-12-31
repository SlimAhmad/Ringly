namespace Ringly.Client.Audio;

// The device's microphone and speaker, in mono samples between -1 and 1.
internal interface IAudioDevices : IDisposable
{
    IDisposable OpenMicrophone(int sampleRate, MicrophoneCallback onSamples);
    IDisposable OpenSpeaker(int sampleRate, SpeakerCallback fillSamples, bool isRingtone = false);
}

internal delegate void MicrophoneCallback(ReadOnlySpan<float> samples);

internal delegate void SpeakerCallback(Span<float> samples);
