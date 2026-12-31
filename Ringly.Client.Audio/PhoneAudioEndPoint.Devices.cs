using Microsoft.Extensions.Logging;
using SIPSorceryMedia.Abstractions;

namespace Ringly.Client.Audio;

public partial class PhoneAudioEndPoint
{
    private static List<AudioFormat> OrderFormats(IEnumerable<AudioFormat> formats)
    {
        AudioCodecsEnum[] preferredCodecs =
        [
            AudioCodecsEnum.OPUS,
            AudioCodecsEnum.G722,
            AudioCodecsEnum.PCMU,
            AudioCodecsEnum.PCMA
        ];

        return formats.Where(format => preferredCodecs.Contains(format.Codec))
            .OrderBy(format => Array.IndexOf(preferredCodecs, format.Codec))
                .ToList();
    }

    private void OpenMicrophone()
    {
        lock (this.deviceLock)
        {
            if (this.microphone is not null)
            {
                return;
            }

            int sampleRate = this.formatManager.SelectedFormat.ClockRate;
            this.packet = new float[sampleRate * PacketMilliseconds / 1000];
            this.packetCount = 0;
            this.isMuted = false;
            this.PrepareEchoCanceller(sampleRate);

            try
            {
                this.microphone = this.audioDevices.OpenMicrophone(sampleRate, this.CollectMicrophone);
            }
            catch (Exception exception)
            {
                this.logger.LogError(exception, "Ringly: the microphone can't be opened.");
                this.OnAudioSourceError?.Invoke($"The microphone can't be opened: {exception.Message}");
            }
        }
    }

    private void OpenSpeaker()
    {
        lock (this.deviceLock)
        {
            if (this.speaker is not null)
            {
                return;
            }

            int sampleRate = this.formatManager.SelectedFormat.ClockRate;
            this.jitterBuffer = new JitterBuffer(sampleRate);
            this.isSpeakerPaused = false;
            this.PrepareEchoCanceller(sampleRate);

            try
            {
                this.speaker = this.audioDevices.OpenSpeaker(sampleRate, this.FillSpeaker);
            }
            catch (Exception exception)
            {
                this.logger.LogError(exception, "Ringly: the speaker can't be opened.");
                this.OnAudioSinkError?.Invoke($"The speaker can't be opened: {exception.Message}");
            }
        }
    }

    private void CloseMicrophone()
    {
        lock (this.deviceLock)
        {
            this.microphone?.Dispose();
            this.microphone = null;
            this.ReleaseEchoCanceller();
        }
    }

    private void CloseSpeaker()
    {
        lock (this.deviceLock)
        {
            this.speaker?.Dispose();
            this.speaker = null;
            this.ReleaseEchoCanceller();
        }
    }

    // Shared by the microphone and the speaker, whichever opens first.
    private void PrepareEchoCanceller(int sampleRate)
    {
        if (!this.options.EchoCancelling || this.echoCanceller is not null)
        {
            return;
        }

        try
        {
            this.echoCanceller = CreateEchoCanceller(sampleRate);
        }
        catch (Exception exception)
        {
            // It has no version for every device.
            this.logger.LogWarning(exception, "Ringly: this device has no echo cancelling.");
        }
    }

#if ANDROID
    // Android cancels echo itself for a microphone that is opened for calls, which SoundFlowDevices does.
    private static IEchoCanceller? CreateEchoCanceller(int sampleRate) =>
        null;
#else
    private static IEchoCanceller? CreateEchoCanceller(int sampleRate) =>
        new EchoCanceller(sampleRate, usesMobileMode: OperatingSystem.IsIOS());
#endif

    private void ReleaseEchoCanceller()
    {
        if (this.microphone is null && this.speaker is null)
        {
            this.echoCanceller?.Dispose();
            this.echoCanceller = null;
        }
    }

    private void FillSpeaker(Span<float> samples)
    {
        this.jitterBuffer?.Read(samples);

        if (this.isSpeakerPaused)
        {
            samples.Clear();
        }

        this.echoCanceller?.HearSpeaker(samples);
    }

    private void CollectMicrophone(ReadOnlySpan<float> samples)
    {
        foreach (float sample in samples)
        {
            this.packet[this.packetCount++] = sample;

            if (this.packetCount == this.packet.Length)
            {
                this.packetCount = 0;
                this.SendPacket();
            }
        }
    }

    private void SendPacket()
    {
        // Runs on the sound device's own thread, where an exception would end the app.
        try
        {
            if (this.echoCanceller is IEchoCanceller canceller)
            {
                for (int start = 0; start < this.packet.Length; start += canceller.FrameSize)
                {
                    canceller.CleanMicrophone(this.packet.AsSpan(start, canceller.FrameSize));
                }
            }

            AudioFormat format = this.formatManager.SelectedFormat;
            var samples = new short[this.packet.Length * format.ChannelCount];

            for (int index = 0; index < samples.Length && !this.isMuted; index++)
            {
                float sample = this.packet[index / format.ChannelCount];
                samples[index] = (short)(Math.Clamp(sample, -1f, 1f) * short.MaxValue);
            }

            byte[] encodedSamples = this.audioEncoder.EncodeAudio(samples, format);
            uint duration = (uint)(format.RtpClockRate * PacketMilliseconds / 1000);

            this.OnAudioSourceEncodedSample?.Invoke(duration, encodedSamples);

            this.OnAudioSourceEncodedFrameReady?.Invoke(
                new EncodedAudioFrame(0, format, PacketMilliseconds, encodedSamples));
        }
        catch (Exception exception)
        {
            this.logger.LogError(exception, "Ringly: sending sound failed.");
        }
    }

    private void Play(byte[] encodedSamples, AudioFormat format)
    {
        if (this.jitterBuffer is not JitterBuffer openBuffer || encodedSamples.Length == 0)
        {
            return;
        }

        short[] samples = this.audioEncoder.DecodeAudio(encodedSamples, format);

        if (format.ChannelCount > 1)
        {
            samples = MixToMono(samples, format.ChannelCount);
        }

        openBuffer.Write(samples);
    }

    private static short[] MixToMono(short[] samples, int channelCount)
    {
        var monoSamples = new short[samples.Length / channelCount];

        for (int index = 0; index < monoSamples.Length; index++)
        {
            int sum = 0;

            for (int channel = 0; channel < channelCount; channel++)
            {
                sum += samples[(index * channelCount) + channel];
            }

            monoSamples[index] = (short)(sum / channelCount);
        }

        return monoSamples;
    }
}
