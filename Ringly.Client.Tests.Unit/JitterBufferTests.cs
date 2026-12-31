using FluentAssertions;
using Ringly.Client.Audio;

namespace Ringly.Client.Tests.Unit;

public class JitterBufferTests
{
    [Fact]
    public void ShouldWaitForEnoughSoundBeforePlaying()
    {
        // given
        var jitterBuffer = new JitterBuffer(sampleRate: 1000, prefillMilliseconds: 60, maximumMilliseconds: 200);
        var output = new float[20];

        // when, then
        jitterBuffer.Write(Enumerable.Repeat((short)16384, 40).ToArray());
        jitterBuffer.Read(output);
        output.Should().OnlyContain(sample => sample == 0);

        jitterBuffer.Write(Enumerable.Repeat((short)16384, 20).ToArray());
        jitterBuffer.Read(output);
        output.Should().OnlyContain(sample => sample == 0.5f);
    }

    [Fact]
    public void ShouldPlaySilenceWhenItRunsOutAndThenWaitAgain()
    {
        // given
        var jitterBuffer = new JitterBuffer(sampleRate: 1000, prefillMilliseconds: 10, maximumMilliseconds: 200);
        var output = new float[20];
        jitterBuffer.Write(Enumerable.Repeat((short)16384, 10).ToArray());

        // when
        jitterBuffer.Read(output);

        // then
        output[..10].Should().OnlyContain(sample => sample == 0.5f);
        output[10..].Should().OnlyContain(sample => sample == 0);

        // and then
        jitterBuffer.Read(output);
        jitterBuffer.Write(Enumerable.Repeat((short)16384, 5).ToArray());
        jitterBuffer.Read(output);
        output.Should().OnlyContain(sample => sample == 0);
    }

    [Fact]
    public void ShouldDropTheOldestSoundWhenTooMuchPilesUp()
    {
        // given
        var jitterBuffer = new JitterBuffer(sampleRate: 1000, prefillMilliseconds: 10, maximumMilliseconds: 100);
        var output = new float[100];

        // when
        jitterBuffer.Write(Enumerable.Repeat((short)8192, 100).ToArray());
        jitterBuffer.Write(Enumerable.Repeat((short)16384, 100).ToArray());
        jitterBuffer.Read(output);

        // then
        output.Should().OnlyContain(sample => sample == 0.5f);
    }
}
