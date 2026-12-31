using SoundFlow.Abstracts;
using SoundFlow.Abstracts.Devices;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Backends.MiniAudio.Devices;
using SoundFlow.Backends.MiniAudio.Enums;
using SoundFlow.Components;
using SoundFlow.Enums;
using SoundFlow.Structs;

namespace Ringly.Client.Audio;

internal class SoundFlowDevices : IAudioDevices
{
    private readonly IEnumerable<MiniAudioBackend>? backends;
    private readonly Lock engineLock;
    private MiniAudioEngine? audioEngine;

    // No backends means the best one for the device.
    public SoundFlowDevices(IEnumerable<MiniAudioBackend>? backends = null)
    {
        this.backends = backends;
        this.engineLock = new Lock();
    }

    public IDisposable OpenMicrophone(int sampleRate, MicrophoneCallback onSamples)
    {
        AudioCaptureDevice captureDevice = this.GetAudioEngine().InitializeCaptureDevice(
            deviceInfo: null, CreateFormat(sampleRate), CreateConfiguration(isRingtone: false));

        captureDevice.OnAudioProcessed += (samples, capability) => onSamples(samples);
        StartDevice(captureDevice);

        return captureDevice;
    }

    public IDisposable OpenSpeaker(int sampleRate, SpeakerCallback fillSamples, bool isRingtone = false)
    {
        AudioFormat format = CreateFormat(sampleRate);

        AudioPlaybackDevice playbackDevice = this.GetAudioEngine().InitializePlaybackDevice(
            deviceInfo: null, format, CreateConfiguration(isRingtone));

        playbackDevice.MasterMixer.AddComponent(
            new CallbackComponent(this.GetAudioEngine(), format, fillSamples));

        StartDevice(playbackDevice);

        return playbackDevice;
    }

    public void Dispose()
    {
        lock (this.engineLock)
        {
            this.audioEngine?.Dispose();
            this.audioEngine = null;
        }
    }

    // Created on first use, so that an app without any sound device can still start.
    private MiniAudioEngine GetAudioEngine()
    {
        lock (this.engineLock)
        {
            return this.audioEngine ??= new MiniAudioEngine(this.backends);
        }
    }

    private static void StartDevice(AudioDevice device)
    {
        try
        {
            device.Start();
        }
        catch
        {
            device.Dispose();

            throw;
        }
    }

    private static AudioFormat CreateFormat(int sampleRate) =>
        new()
        {
            Format = SampleFormat.F32,
            Channels = 1,
            Layout = ChannelLayout.Mono,
            SampleRate = sampleRate
        };

    // Android picks the earpiece, the volume keys' target and its own echo cancelling from these.
    private static MiniAudioDeviceConfig CreateConfiguration(bool isRingtone) =>
        new()
        {
            PeriodSizeInMilliseconds = 10,

            OpenSL = new OpenSlSettings
            {
                StreamType = isRingtone ? OpenSlStreamType.Ring : OpenSlStreamType.Voice,
                RecordingPreset = OpenSlRecordingPreset.VoiceCommunication
            },

            AAudio = new AAudioSettings
            {
                Usage = isRingtone ? AAudioUsage.NotificationRingtone : AAudioUsage.VoiceCommunication,
                ContentType = isRingtone ? AAudioContentType.Sonification : AAudioContentType.Speech,
                InputPreset = AAudioInputPreset.VoiceCommunication
            }
        };

    private class CallbackComponent : SoundComponent
    {
        private readonly SpeakerCallback fillSamples;

        public CallbackComponent(AudioEngine audioEngine, AudioFormat format, SpeakerCallback fillSamples)
            : base(audioEngine, format) =>
                this.fillSamples = fillSamples;

        protected override void GenerateAudio(Span<float> buffer, int channels) =>
            this.fillSamples(buffer);
    }
}
