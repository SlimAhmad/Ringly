using System.Reactive.Subjects;
using FluentAssertions;
using Moq;
using Ringly.Client.Abstractions;
using Ringly.Client.Abstractions.Models;

namespace Ringly.Client.Tests.Unit;

public partial class RinglyPhoneTests
{
    private readonly Mock<ICallClient> callClientMock;
    private readonly Mock<IPhonePlatform> phonePlatformMock;
    private readonly Mock<IRingtonePlayer> ringtonePlayerMock;
    private readonly Subject<CallClientEvent> events;
    private readonly RinglyPhone ringlyPhone;

    public RinglyPhoneTests()
    {
        this.callClientMock = new Mock<ICallClient>();
        this.phonePlatformMock = new Mock<IPhonePlatform>();
        this.ringtonePlayerMock = new Mock<IRingtonePlayer>();
        this.events = new Subject<CallClientEvent>();
        this.callClientMock.Setup(client => client.StreamEvents()).Returns(this.events);

        this.phonePlatformMock.Setup(platform => platform.Dispatch(It.IsAny<Action>()))
            .Callback<Action>(update => update());

        this.phonePlatformMock.Setup(platform => platform.RequestMicrophoneAsync()).ReturnsAsync(true);
        this.phonePlatformMock.SetupGet(platform => platform.HasLoudspeaker).Returns(true);

        this.ringlyPhone = new RinglyPhone(
            this.callClientMock.Object,
            this.phonePlatformMock.Object,
            this.ringtonePlayerMock.Object);
    }

    private async Task SignInAsync()
    {
        bool isSignedIn = await this.ringlyPhone.SignInAsync("1000", "password");
        isSignedIn.Should().BeTrue();
    }

    private async Task<CallHandle> ReceiveCallAsync()
    {
        await this.SignInAsync();
        CallHandle handle = CreateHandle();
        this.Raise(CallClientEventTypes.IncomingCall, handle, remoteExtension: "1001");

        return handle;
    }

    private async Task<CallHandle> StartCallAsync()
    {
        CallHandle handle = await this.ReceiveCallAsync();
        await this.ringlyPhone.AnswerAsync();

        return handle;
    }

    private void Raise(
        string eventType, CallHandle handle, string remoteExtension = "", string reason = "") =>
            this.events.OnNext(new CallClientEvent
            {
                EventType = eventType,
                Handle = handle,
                OccurredDate = DateTimeOffset.UtcNow,
                RemoteExtension = remoteExtension,
                Reason = reason
            });

    private static CallHandle CreateHandle() => new() { Id = Guid.NewGuid().ToString() };
}
