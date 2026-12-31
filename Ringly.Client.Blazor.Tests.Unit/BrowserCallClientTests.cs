using FluentAssertions;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;
using Ringly.Client.Abstractions.Models;

namespace Ringly.Client.Blazor.Tests.Unit;

public class BrowserCallClientTests
{
    private readonly PretendBrowser browser = new();
    private readonly BrowserPhone browserPhone;
    private readonly BrowserCallClient callClient;

    public BrowserCallClientTests()
    {
        this.browserPhone = new BrowserPhone(this.browser, Options.Create(new RinglyPhoneOptions
        {
            Server = "wss://calls.example.com/ws",
            IceServerUrls = ["stun:calls.example.com", "turn:calls.example.com"],
            IceServerUsername = "someone",
            IceServerCredential = "something"
        }));

        this.callClient = new BrowserCallClient(this.browserPhone);
    }

    [Fact]
    public async Task ShouldSignInAsync()
    {
        // given
        var credentials = new SipCredentials { Extension = "1000", Password = "secret" };

        // when
        await this.callClient.RegisterAsync(credentials);

        // then
        this.browser.Calls.Select(call => call.Method).Should().Equal("import", "createPhone", "signIn");
        this.browser.Calls.Last().Arguments.Should().Equal("1000", "secret");
    }

    [Fact]
    public async Task ShouldGiveOnlyTurnServersAUserNameAsync()
    {
        // when
        await this.callClient.UnregisterAsync();

        // then
        this.browser.OptionsJson.Should().Be(
            """{"server":"wss://calls.example.com/ws","iceServers":[{"urls":"stun:calls.example.com"},"""
                + """{"urls":"turn:calls.example.com","username":"someone","credential":"something"}]}""");
    }

    [Fact]
    public async Task ShouldThrowWhatTheBrowserSaysWhenSigningInFailsAsync()
    {
        // given
        this.browser.Answers["signIn"] = () => "The extension or password is wrong.";

        // when
        Func<Task> signIn = () => this.callClient.RegisterAsync(
            new SipCredentials { Extension = "1000", Password = "wrong" }).AsTask();

        // then
        await signIn.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("The extension or password is wrong.");
    }

    [Fact]
    public async Task ShouldLoadTheScriptAgainAfterAFailedDownloadAsync()
    {
        // given
        this.browser.Answers["import"] = () => throw new JSException("Failed to fetch.");
        Func<Task> signOut = () => this.callClient.UnregisterAsync().AsTask();
        await signOut.Should().ThrowAsync<JSException>();
        this.browser.Answers.Remove("import");

        // when, then
        await signOut.Should().NotThrowAsync();
    }

    [Fact]
    public async Task ShouldCompleteTheCallWhenItIsAnsweredAsync()
    {
        // given
        this.browser.Answers["call"] = () => "call-1";
        var events = new List<CallClientEvent>();
        using IDisposable subscription = this.callClient.StreamEvents().Subscribe(events.Add);

        // when
        Task<CallHandle> call = this.callClient.PlaceCallAsync("1001", includeVideo: false).AsTask();
        bool isCompletedEarly = call.IsCompleted;
        this.browserPhone.HandleEvent(CallClientEventTypes.CallAnswered, "call-1", "1001", false, "");
        CallHandle handle = await call;

        // then
        isCompletedEarly.Should().BeFalse();
        handle.Id.Should().Be("call-1");
        this.browser.Calls.Last().Arguments.Should().Equal("1001", false);
        events.Should().ContainSingle().Which.RemoteExtension.Should().Be("1001");
    }

    [Fact]
    public async Task ShouldFailTheCallWhenItEndsBeforeTheBrowserReturnsItsIdAsync()
    {
        // given
        this.browser.Answers["call"] = () =>
        {
            this.browserPhone.HandleEvent(CallClientEventTypes.CallPlaced, "call-1", "1001", false, "");
            this.browserPhone.HandleEvent(CallClientEventTypes.CallFailed, "call-1", "1001", false, "486 Busy");

            return "call-1";
        };

        // when
        Func<Task> call = () => this.callClient.PlaceCallAsync("1001").AsTask();

        // then
        await call.Should().ThrowAsync<InvalidOperationException>().WithMessage("*486 Busy*");
    }

    [Fact]
    public async Task ShouldLeaveTheCallWaitingWhenAnotherCallEndsAsync()
    {
        // given
        this.browser.Answers["call"] = () => "call-2";
        Task<CallHandle> call = this.callClient.PlaceCallAsync("1001").AsTask();

        // when
        this.browserPhone.HandleEvent(CallClientEventTypes.CallHungup, "call-1", "1002", false, "");

        // then
        call.IsCompleted.Should().BeFalse();
        this.callClient.Dispose();
        await call.Invoking(waiting => waiting).Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task ShouldPassEveryOtherActionToTheBrowserAsync()
    {
        // given
        var handle = new CallHandle { Id = "call-1" };

        // when
        await this.callClient.AnswerCallAsync(handle);
        await this.callClient.SendDigitsAsync(handle, "5#");
        await this.callClient.MuteAsync();
        await this.callClient.UnmuteAsync();
        await this.callClient.MuteVideoAsync();
        await this.callClient.UnmuteVideoAsync();
        await this.callClient.HangupAsync(handle);

        // then
        this.browser.Calls.Skip(2).Select(call => $"{call.Method} {string.Join(' ', call.Arguments)}")
            .Should().Equal(
                "answer call-1",
                "sendDigits call-1 5#",
                "setTrackEnabled audio False",
                "setTrackEnabled audio True",
                "setTrackEnabled video False",
                "setTrackEnabled video True",
                "hangUp call-1");
    }

    [Fact]
    public async Task ShouldNotLoadTheScriptOnlyToDisposeOfItAsync()
    {
        // when
        await this.browserPhone.DisposeAsync();

        // then
        this.browser.Calls.Should().BeEmpty();
    }

    [Fact]
    public async Task ShouldDisposeQuietlyWhenThePageIsGoneAsync()
    {
        // given
        await this.callClient.UnregisterAsync();
        this.browser.Answers["dispose"] = () => throw new JSDisconnectedException("Gone.");

        // when
        Func<Task> dispose = () => this.browserPhone.DisposeAsync().AsTask();

        // then
        await dispose.Should().NotThrowAsync();
    }
}
