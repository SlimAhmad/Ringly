using System.Diagnostics;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Moq;
using Ringly.Client.Audio;
using SIPSorceryMedia.Abstractions;
using SoundFlow.Backends.MiniAudio.Enums;

namespace Ringly.Client.Tests.Unit;

public class PhoneAudioEndPointTests
{
    [Fact]
    public void ShouldOfferOpusFirst()
    {
        // given
        using var endPoint = new PhoneAudioEndPoint();

        // when
        List<AudioFormat> formats = endPoint.GetAudioSourceFormats();

        // then
        formats.Select(format => format.Codec).Should().Equal(
            AudioCodecsEnum.OPUS, AudioCodecsEnum.G722, AudioCodecsEnum.PCMU, AudioCodecsEnum.PCMA);
    }

    // SoundFlow's own MiniAudioBackend.Null has a number that miniaudio doesn't know as such.
    private const MiniAudioBackend NullBackend = (MiniAudioBackend)14;

    // Uses the real sound library with its "Null" device, which runs without any sound card.
    [Theory]
    [InlineData(AudioCodecsEnum.OPUS)]
    [InlineData(AudioCodecsEnum.G722)]
    [InlineData(AudioCodecsEnum.PCMU)]
    public async Task ShouldSendAndPlayWithTheRealSoundLibraryAsync(AudioCodecsEnum codec)
    {
        // given
        using var endPoint = new PhoneAudioEndPoint(new SoundFlowDevices([NullBackend]));
        AudioFormat format = endPoint.GetAudioSourceFormats().Single(format => format.Codec == codec);
        endPoint.SetAudioSourceFormat(format);
        endPoint.SetAudioSinkFormat(format);
        var errors = new List<string>();
        var packets = new List<(uint Duration, byte[] Sample)>();
        endPoint.OnAudioSourceError += errors.Add;
        endPoint.OnAudioSinkError += errors.Add;

        endPoint.OnAudioSourceEncodedSample += (duration, sample) =>
        {
            endPoint.GotEncodedMediaFrame(new EncodedAudioFrame(0, format, 20, sample));

            lock (packets)
            {
                packets.Add((duration, sample));
            }
        };

        // when
        var stopwatch = Stopwatch.StartNew();
        await endPoint.StartAudioSink();
        await endPoint.StartAudio();

        // A busy computer starts sound late, so this waits for the packets instead of a fixed time.
        while (CountPackets() < 40 && stopwatch.Elapsed < TimeSpan.FromSeconds(15))
        {
            await Task.Delay(20);
        }

        double mostPackets = stopwatch.ElapsedMilliseconds / 20.0;
        await endPoint.CloseAudio();
        await endPoint.CloseAudioSink();

        // then
        errors.Should().BeEmpty();
        packets.Count.Should().BeGreaterThanOrEqualTo(40);
        packets.Count.Should().BeLessThan((int)mostPackets + 15, "a packet holds 20 ms");
        packets.Should().OnlyContain(packet => packet.Duration == format.RtpClockRate / 50);
        packets.Should().OnlyContain(packet => packet.Sample.Length > 0);

        int CountPackets()
        {
            lock (packets)
            {
                return packets.Count;
            }
        }
    }

    [Fact]
    public async Task ShouldReportAMicrophoneThatCannotBeOpenedAsync()
    {
        // given
        var audioDevicesMock = new Mock<IAudioDevices>();

        audioDevicesMock.Setup(devices => devices.OpenMicrophone(It.IsAny<int>(), It.IsAny<MicrophoneCallback>()))
            .Throws(new InvalidOperationException("in use"));

        using var endPoint = new PhoneAudioEndPoint(audioDevicesMock.Object);
        endPoint.SetAudioSourceFormat(endPoint.GetAudioSourceFormats().First());
        string? error = null;
        endPoint.OnAudioSourceError += message => error = message;

        // when
        await endPoint.StartAudio();

        // then
        error.Should().Contain("in use");
    }

    // The echo canceller comes with this platform's native library, so this also proves it loads.
    [Fact]
    public void ShouldRemoveTheSpeakersSoundFromTheMicrophone()
    {
        // given
        const int sampleRate = 48000;
        using var echoCanceller = new EchoCanceller(sampleRate, usesMobileMode: false);
        var random = new Random(1);
        var delayedFrames = new Queue<float[]>(Enumerable.Range(0, 5).Select(_ => new float[480]));
        double heardEnergy = 0;
        double remainingEnergy = 0;

        // when
        for (int frameNumber = 0; frameNumber < 600; frameNumber++)
        {
            float loudness = frameNumber % 40 < 25 ? 0.3f : 0.02f;
            float[] speakerFrame = Enumerable.Range(0, 480)
                .Select(_ => loudness * ((random.NextSingle() * 2) - 1)).ToArray();

            echoCanceller.HearSpeaker(speakerFrame);
            delayedFrames.Enqueue(speakerFrame);
            float[] microphoneFrame = delayedFrames.Dequeue().Select(sample => sample * 0.5f).ToArray();
            double energyBefore = microphoneFrame.Sum(sample => (double)sample * sample);
            echoCanceller.CleanMicrophone(microphoneFrame);

            if (frameNumber > 300)
            {
                heardEnergy += energyBefore;
                remainingEnergy += microphoneFrame.Sum(sample => (double)sample * sample);
            }
        }

        // then
        remainingEnergy.Should().BeLessThan(heardEnergy / 100, "at least 20 dB of echo should be gone");
    }
}
