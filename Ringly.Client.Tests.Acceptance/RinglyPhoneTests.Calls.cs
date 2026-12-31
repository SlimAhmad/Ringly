using System.Diagnostics;
using FluentAssertions;
using SIPSorceryMedia.Abstractions;

namespace Ringly.Client.Tests.Acceptance;

public partial class RinglyPhoneTests
{
    [Theory]
    [InlineData(WebSocketServer)]
    [InlineData(UdpServer)]
    public async Task ShouldCarrySoundBothWaysAndEndAsync(string server)
    {
        // given
        await using TestPhone caller = CreatePhone(CallerTone, server);
        await using TestPhone receiver = CreatePhone(ReceiverTone, server);
        await caller.SignInAsync("1003");
        await receiver.SignInAsync("1004");

        // when
        Task<bool> call = caller.Phone.CallAsync("*1004").AsTask();
        await WaitForAsync(() => receiver.Phone.IsRinging, "the other phone should ring");
        string? shownCaller = receiver.Phone.RemoteExtension;
        bool isAnswered = await receiver.Phone.AnswerAsync();
        bool isConnected = await call;

        // then
        shownCaller.Should().Be("1003");
        isAnswered.Should().BeTrue(receiver.Phone.ErrorMessage);
        isConnected.Should().BeTrue(caller.Phone.ErrorMessage);

        await WaitForAsync(
            () => receiver.Devices.MeasureTone(CallerTone) > 0.8, "the receiver should hear the caller");

        await WaitForAsync(
            () => caller.Devices.MeasureTone(ReceiverTone) > 0.8, "the caller should hear the receiver");

        await caller.Phone.HangUpAsync();
        await WaitForAsync(() => receiver.Phone.IsReady, "the other phone should see the call end");
        await WaitForAsync(() => !caller.Devices.IsMicrophoneOpen, "the microphone should be released");
        await WaitForAsync(() => !receiver.Devices.IsMicrophoneOpen, "the microphone should be released");
        caller.Phone.ErrorMessage.Should().BeNull();
    }

    [Theory]
    [InlineData(AudioCodecsEnum.OPUS)]
    [InlineData(AudioCodecsEnum.PCMU)]
    public async Task ShouldHearItselfOnTheEchoExtensionAsync(AudioCodecsEnum codec)
    {
        // given
        await using TestPhone phone = CreatePhone(CallerTone, codec: codec);
        await phone.SignInAsync("1003");

        // when
        bool isConnected = await phone.Phone.CallAsync("600");

        // then
        isConnected.Should().BeTrue(phone.Phone.ErrorMessage);
        await WaitForAsync(() => phone.Devices.MeasureTone(CallerTone) > 0.8, "it should hear itself");

        // and then muting silences it, and unmuting brings it back
        await phone.Phone.SetMutedAsync(true);
        phone.Phone.IsMuted.Should().BeTrue();
        await WaitForAsync(() => phone.Devices.MeasureTone(CallerTone) == 0, "it should be silent");
        await phone.Phone.SetMutedAsync(false);
        await WaitForAsync(() => phone.Devices.MeasureTone(CallerTone) > 0.8, "it should hear itself again");
    }

    [Fact]
    public async Task ShouldStopRingingWhenTheCallerGivesUpAsync()
    {
        // given
        await using TestPhone caller = CreatePhone();
        await using TestPhone receiver = CreatePhone();
        await caller.SignInAsync("1003");
        await receiver.SignInAsync("1004");

        // when
        Task<bool> call = caller.Phone.CallAsync("*1004").AsTask();
        await WaitForAsync(() => receiver.Phone.IsRinging, "the other phone should ring");
        await caller.Phone.HangUpAsync();

        // then
        (await call).Should().BeFalse();
        caller.Phone.IsReady.Should().BeTrue();
        caller.Phone.ErrorMessage.Should().BeNull();
        await WaitForAsync(() => receiver.Phone.IsReady, "the other phone should stop ringing");
    }

    [Fact]
    public async Task ShouldTellTheCallerWhenDeclinedAndStillTakeTheNextCallAsync()
    {
        // given
        await using TestPhone caller = CreatePhone();
        await using TestPhone receiver = CreatePhone(ReceiverTone);
        await caller.SignInAsync("1003");
        await receiver.SignInAsync("1004");

        // when
        Task<bool> declinedCall = caller.Phone.CallAsync("*1004").AsTask();
        await WaitForAsync(() => receiver.Phone.IsRinging, "the other phone should ring");
        await receiver.Phone.HangUpAsync();

        // then
        (await declinedCall).Should().BeFalse();
        caller.Phone.IsReady.Should().BeTrue();
        caller.Phone.ErrorMessage.Should().NotBeNullOrEmpty();

        // and then
        Task<bool> nextCall = caller.Phone.CallAsync("*1004").AsTask();
        await WaitForAsync(() => receiver.Phone.IsRinging, "the other phone should ring again");
        (await receiver.Phone.AnswerAsync()).Should().BeTrue();
        (await nextCall).Should().BeTrue();
        await receiver.Phone.HangUpAsync();
        await WaitForAsync(() => caller.Phone.IsReady, "the caller should see the call end");
    }

    [Fact]
    public async Task ShouldRefuseAThirdCallerWhileInACallAsync()
    {
        // given
        await using TestPhone caller = CreatePhone();
        await using TestPhone receiver = CreatePhone(ReceiverTone);
        await using TestPhone thirdPhone = CreatePhone();
        await caller.SignInAsync("1003");
        await receiver.SignInAsync("1004");
        await thirdPhone.SignInAsync("1001");

        Task<bool> call = caller.Phone.CallAsync("*1004").AsTask();
        await WaitForAsync(() => receiver.Phone.IsRinging, "the other phone should ring");
        await receiver.Phone.AnswerAsync();
        await call;

        var stopwatch = Stopwatch.StartNew();

        // when
        bool isConnected = await thirdPhone.Phone.CallAsync("*1004");

        // then
        isConnected.Should().BeFalse();
        stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(5), "it should be busy, not ringing");
        receiver.Phone.IsInCall.Should().BeTrue();
        caller.Phone.IsInCall.Should().BeTrue();
        receiver.Devices.Forget();
        await WaitForAsync(() => receiver.Devices.MeasureTone(CallerTone) > 0.8, "the call should go on");
    }
}
