using System.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SIPSorcery.Media;
using SIPSorceryMedia.Abstractions;

namespace Ringly.Client.Audio;

// The device's microphone and speaker for a call.
public partial class PhoneAudioEndPoint : IAudioSource, IAudioSink, IDisposable
{
    private const int PacketMilliseconds = 20;

    private readonly IAudioDevices audioDevices;
    private readonly PhoneAudioOptions options;
    private readonly ILogger<PhoneAudioEndPoint> logger;
    private readonly IAudioEncoder audioEncoder;
    private readonly MediaFormatManager<AudioFormat> formatManager;
    private readonly Lock deviceLock;
    private IDisposable? microphone;
    private IDisposable? speaker;
    private IEchoCanceller? echoCanceller;
    private JitterBuffer? jitterBuffer;
    private float[] packet = [];
    private int packetCount;
    private volatile bool isMuted;
    private volatile bool isSpeakerPaused;

    public PhoneAudioEndPoint(
        IOptions<PhoneAudioOptions>? options = null,
        ILogger<PhoneAudioEndPoint>? logger = null)
        : this(new SoundFlowDevices(), options, logger)
    {
    }

    internal PhoneAudioEndPoint(
        IAudioDevices audioDevices,
        IOptions<PhoneAudioOptions>? options = null,
        ILogger<PhoneAudioEndPoint>? logger = null)
    {
        this.audioDevices = audioDevices;
        this.options = options?.Value ?? new PhoneAudioOptions();
        this.logger = logger ?? NullLogger<PhoneAudioEndPoint>.Instance;
        this.deviceLock = new Lock();

        // Opus sounds best and copes best with a poor network; the others are for servers without it.
        this.audioEncoder = new AudioEncoder(includeLinearFormats: false, includeOpus: true);
        this.formatManager = new MediaFormatManager<AudioFormat>(OrderFormats(this.audioEncoder.SupportedFormats));
    }

    public event EncodedSampleDelegate? OnAudioSourceEncodedSample;
    public event Action<EncodedAudioFrame>? OnAudioSourceEncodedFrameReady;
    public event SourceErrorDelegate? OnAudioSourceError;
    public event SourceErrorDelegate? OnAudioSinkError;

    // Never raised: the interface has it for sources that hand out sound before encoding.
    public event RawAudioSampleDelegate? OnAudioSourceRawSample
    {
        add { }
        remove { }
    }

    public List<AudioFormat> GetAudioSourceFormats() => this.formatManager.GetSourceFormats();
    public List<AudioFormat> GetAudioSinkFormats() => this.formatManager.GetSourceFormats();
    public void SetAudioSourceFormat(AudioFormat audioFormat) => this.formatManager.SetSelectedFormat(audioFormat);
    public void SetAudioSinkFormat(AudioFormat audioFormat) => this.formatManager.SetSelectedFormat(audioFormat);
    public void RestrictFormats(Func<AudioFormat, bool> filter) => this.formatManager.RestrictFormats(filter);
    public bool HasEncodedAudioSubscribers() => this.OnAudioSourceEncodedSample is not null;
    public bool IsAudioSourcePaused() => this.isMuted;

    public void ExternalAudioSourceRawSample(
        AudioSamplingRatesEnum samplingRate, uint durationMilliseconds, short[] sample) =>
            throw new NotSupportedException("The sound comes from the device's microphone.");

    // Muting keeps sending, in silence: phone servers hang up on a side that sends nothing.
    public Task PauseAudio()
    {
        this.isMuted = true;

        return Task.CompletedTask;
    }

    public Task ResumeAudio()
    {
        this.isMuted = false;

        return Task.CompletedTask;
    }

    public Task PauseAudioSink()
    {
        this.isSpeakerPaused = true;

        return Task.CompletedTask;
    }

    public Task ResumeAudioSink()
    {
        this.isSpeakerPaused = false;

        return Task.CompletedTask;
    }

    // Opening a device can take a moment, which must not hold up the call's own messages.
    public Task StartAudio() => Task.Run(this.OpenMicrophone);
    public Task StartAudioSink() => Task.Run(this.OpenSpeaker);
    public Task CloseAudio() => Task.Run(this.CloseMicrophone);
    public Task CloseAudioSink() => Task.Run(this.CloseSpeaker);

    [Obsolete("Use GotEncodedMediaFrame.")]
    public void GotAudioRtp(
        IPEndPoint remoteEndPoint,
        uint ssrc,
        uint seqnum,
        uint timestamp,
        int payloadID,
        bool marker,
        byte[] payload) =>
            this.Play(payload, this.formatManager.SelectedFormat);

    public void GotEncodedMediaFrame(EncodedAudioFrame encodedMediaFrame) =>
        this.Play(encodedMediaFrame.EncodedAudio, encodedMediaFrame.AudioFormat);

    public void Dispose()
    {
        this.CloseMicrophone();
        this.CloseSpeaker();
        this.audioDevices.Dispose();
        (this.audioEncoder as IDisposable)?.Dispose();
    }
}
