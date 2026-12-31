using FluentAssertions;
using Moq;
using Ringly.Client.Abstractions.Models;

namespace Ringly.Client.Tests.Unit;

public partial class RinglyPhoneTests
{
    [Fact]
    public async Task ShouldCallAsync()
    {
        // given
        await this.SignInAsync();
        CallHandle handle = CreateHandle();

        this.callClientMock.Setup(client => client.PlaceCallAsync("1001", false)).ReturnsAsync(() =>
        {
            this.Raise(CallClientEventTypes.CallPlaced, handle);
            this.ringlyPhone.State.Should().Be(PhoneState.Calling);
            this.Raise(CallClientEventTypes.CallAnswered, handle);

            return handle;
        });

        // when
        bool isConnected = await this.ringlyPhone.CallAsync("1001");

        // then
        isConnected.Should().BeTrue();
        this.ringlyPhone.State.Should().Be(PhoneState.InCall);
        this.ringlyPhone.RemoteExtension.Should().Be("1001");
        this.ringlyPhone.AnsweredDate.Should().NotBeNull();
        this.phonePlatformMock.Verify(platform => platform.StartCallAudioAsync(), Times.Once);
        this.ringtonePlayerMock.Verify(player => player.PlayOutgoingAsync(), Times.Once);
        this.ringtonePlayerMock.Verify(player => player.StopAsync(), Times.Once);
    }

    [Fact]
    public async Task ShouldNotCallBeforeSigningInAsync()
    {
        // when
        bool isConnected = await this.ringlyPhone.CallAsync("1001");

        // then
        isConnected.Should().BeFalse();

        this.callClientMock.Verify(
            client => client.PlaceCallAsync(It.IsAny<string>(), It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public async Task ShouldNotCallWithoutTheMicrophoneAsync()
    {
        // given
        await this.SignInAsync();
        this.phonePlatformMock.Setup(platform => platform.RequestMicrophoneAsync()).ReturnsAsync(false);

        // when
        bool isConnected = await this.ringlyPhone.CallAsync("1001");

        // then
        isConnected.Should().BeFalse();
        this.ringlyPhone.IsReady.Should().BeTrue();
        this.ringlyPhone.ErrorMessage.Should().Contain("microphone");

        this.callClientMock.Verify(
            client => client.PlaceCallAsync(It.IsAny<string>(), It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public async Task ShouldSayWhyACallDidNotConnectAsync()
    {
        // given
        await this.SignInAsync();
        CallHandle handle = CreateHandle();

        this.callClientMock.Setup(client => client.PlaceCallAsync("1001", false)).Returns(() =>
        {
            this.Raise(CallClientEventTypes.CallPlaced, handle);
            this.Raise(CallClientEventTypes.CallFailed, handle, reason: "Busy Here");

            throw new InvalidOperationException();
        });

        // when
        bool isConnected = await this.ringlyPhone.CallAsync("1001");

        // then
        isConnected.Should().BeFalse();
        this.ringlyPhone.IsReady.Should().BeTrue();
        this.ringlyPhone.ErrorMessage.Should().Contain("1001").And.Contain("Busy Here");
    }

    [Fact]
    public async Task ShouldCancelACallThatIsStillRingingAsync()
    {
        // given
        await this.SignInAsync();
        CallHandle handle = CreateHandle();
        var placedCall = new TaskCompletionSource<CallHandle>();

        this.callClientMock.Setup(client => client.PlaceCallAsync("1001", false))
            .Returns(new ValueTask<CallHandle>(placedCall.Task));

        Task<bool> call = this.ringlyPhone.CallAsync("1001").AsTask();
        this.Raise(CallClientEventTypes.CallPlaced, handle);

        // when
        await this.ringlyPhone.HangUpAsync();
        placedCall.SetException(new InvalidOperationException());

        // then
        (await call).Should().BeFalse();
        this.ringlyPhone.IsReady.Should().BeTrue();
        this.ringlyPhone.ErrorMessage.Should().BeNull();
        this.callClientMock.Verify(client => client.HangupAsync(handle), Times.Once);
    }

    [Fact]
    public async Task ShouldRingAndAnswerAsync()
    {
        // given
        CallHandle handle = await this.ReceiveCallAsync();
        PhoneState ringingState = this.ringlyPhone.State;

        // when
        bool isAnswered = await this.ringlyPhone.AnswerAsync();

        // then
        ringingState.Should().Be(PhoneState.Ringing);
        isAnswered.Should().BeTrue();
        this.ringlyPhone.State.Should().Be(PhoneState.InCall);
        this.ringlyPhone.RemoteExtension.Should().Be("1001");
        this.ringtonePlayerMock.Verify(player => player.PlayIncomingAsync(), Times.Once);
        this.callClientMock.Verify(client => client.AnswerCallAsync(handle), Times.Once);
    }

    [Fact]
    public async Task ShouldStopRingingWhenTheCallerGivesUpAsync()
    {
        // given
        CallHandle handle = await this.ReceiveCallAsync();

        // when
        this.Raise(CallClientEventTypes.CallHungup, handle);

        // then
        this.ringlyPhone.IsReady.Should().BeTrue();
        this.ringlyPhone.RemoteExtension.Should().BeNull();
        this.ringtonePlayerMock.Verify(player => player.StopAsync(), Times.Once);
        (await this.ringlyPhone.AnswerAsync()).Should().BeFalse();
    }

    [Fact]
    public async Task ShouldDeclineASecondCallerAndKeepTheCallAsync()
    {
        // given
        CallHandle currentCall = await this.StartCallAsync();
        CallHandle secondCall = CreateHandle();

        // when
        this.Raise(CallClientEventTypes.IncomingCall, secondCall, remoteExtension: "1002");
        this.Raise(CallClientEventTypes.CallHungup, secondCall);

        // then
        this.ringlyPhone.IsInCall.Should().BeTrue();
        this.ringlyPhone.RemoteExtension.Should().Be("1001");
        this.callClientMock.Verify(client => client.HangupAsync(secondCall), Times.Once);
        this.callClientMock.Verify(client => client.HangupAsync(currentCall), Times.Never);
    }

    [Fact]
    public async Task ShouldMuteAndForgetItAfterTheCallAsync()
    {
        // given
        await this.StartCallAsync();

        // when
        await this.ringlyPhone.SetMutedAsync(true);
        bool wasMuted = this.ringlyPhone.IsMuted;
        await this.ringlyPhone.HangUpAsync();

        // then
        wasMuted.Should().BeTrue();
        this.ringlyPhone.IsMuted.Should().BeFalse();
        this.callClientMock.Verify(client => client.MuteAsync(), Times.Once);
        this.phonePlatformMock.Verify(platform => platform.StopCallAudioAsync(), Times.Once);
    }

    [Fact]
    public async Task ShouldMuteVideoOnlyInAVideoCallAsync()
    {
        // given
        await this.SignInAsync();
        CallHandle handle = CreateHandle();
        this.callClientMock.Setup(client => client.PlaceCallAsync("1001", true)).ReturnsAsync(handle);
        await this.ringlyPhone.SetVideoMutedAsync(true);

        // when
        await this.ringlyPhone.CallAsync("1001", includeVideo: true);
        await this.ringlyPhone.SetVideoMutedAsync(true);

        // then
        this.ringlyPhone.IncludesVideo.Should().BeTrue();
        this.ringlyPhone.IsVideoMuted.Should().BeTrue();
        this.callClientMock.Verify(client => client.MuteVideoAsync(), Times.Once);
    }

    [Fact]
    public async Task ShouldSwitchTheLoudspeakerAsync()
    {
        // given
        await this.StartCallAsync();

        // when
        await this.ringlyPhone.SetLoudspeakerAsync(true);

        // then
        this.ringlyPhone.IsLoudspeakerOn.Should().BeTrue();
        this.phonePlatformMock.Verify(platform => platform.SetLoudspeakerAsync(true), Times.Once);
    }

    [Fact]
    public async Task ShouldSendDigitsOnlyDuringACallAsync()
    {
        // when
        await this.ringlyPhone.SendDigitsAsync("1");
        CallHandle handle = await this.StartCallAsync();
        await this.ringlyPhone.SendDigitsAsync("2#");

        // then
        this.callClientMock.Verify(
            client => client.SendDigitsAsync(It.IsAny<CallHandle>(), It.IsAny<string>()), Times.Once);

        this.callClientMock.Verify(client => client.SendDigitsAsync(handle, "2#"), Times.Once);
    }

    [Fact]
    public async Task ShouldKeepTheCallWhenTheRingtoneFailsAsync()
    {
        // given
        this.ringtonePlayerMock.Setup(player => player.PlayIncomingAsync())
            .ThrowsAsync(new InvalidOperationException("no speaker"));

        // when
        await this.ReceiveCallAsync();
        bool isAnswered = await this.ringlyPhone.AnswerAsync();

        // then
        isAnswered.Should().BeTrue();
    }

    [Fact]
    public async Task ShouldSayWhenTheMicrophoneFailsAndKeepTheCallAsync()
    {
        // given
        CallHandle handle = await this.StartCallAsync();

        // when
        this.Raise(CallClientEventTypes.SoundFailed, handle, reason: "The microphone can't be opened.");

        // then
        this.ringlyPhone.IsInCall.Should().BeTrue();
        this.ringlyPhone.ErrorMessage.Should().Be("The microphone can't be opened.");
    }
}
