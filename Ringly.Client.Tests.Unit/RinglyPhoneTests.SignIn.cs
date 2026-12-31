using FluentAssertions;
using Moq;
using Ringly.Client.Abstractions.Models;

namespace Ringly.Client.Tests.Unit;

public partial class RinglyPhoneTests
{
    [Fact]
    public async Task ShouldSignInAsync()
    {
        // given
        var states = new List<PhoneState>();
        this.ringlyPhone.PropertyChanged += (_, _) => states.Add(this.ringlyPhone.State);

        // when
        bool isSignedIn = await this.ringlyPhone.SignInAsync(" 1000 ", "password");

        // then
        isSignedIn.Should().BeTrue();
        states.Should().Equal(PhoneState.SigningIn, PhoneState.Ready);
        this.ringlyPhone.Extension.Should().Be("1000");

        this.callClientMock.Verify(client => client.RegisterAsync(It.Is<SipCredentials>(credentials =>
            credentials.Extension == "1000" && credentials.Password == "password")), Times.Once);
    }

    [Theory]
    [InlineData("", "password")]
    [InlineData("1000", "")]
    public async Task ShouldNotSignInWithoutAnExtensionAndPasswordAsync(string extension, string password)
    {
        // when
        bool isSignedIn = await this.ringlyPhone.SignInAsync(extension, password);

        // then
        isSignedIn.Should().BeFalse();
        this.ringlyPhone.ErrorMessage.Should().NotBeNullOrEmpty();
        this.callClientMock.Verify(client => client.RegisterAsync(It.IsAny<SipCredentials>()), Times.Never);
    }

    [Fact]
    public async Task ShouldSayWhySigningInFailedAsync()
    {
        // given
        this.callClientMock.Setup(client => client.RegisterAsync(It.IsAny<SipCredentials>()))
            .ThrowsAsync(new InvalidOperationException("The extension or password is wrong."));

        // when
        bool isSignedIn = await this.ringlyPhone.SignInAsync("1000", "wrong");

        // then
        isSignedIn.Should().BeFalse();
        this.ringlyPhone.IsSignedOut.Should().BeTrue();
        this.ringlyPhone.ErrorMessage.Should().Contain("The extension or password is wrong.");
    }

    [Fact]
    public async Task ShouldSignOutAsync()
    {
        // given
        await this.SignInAsync();

        // when
        await this.ringlyPhone.SignOutAsync();

        // then
        this.ringlyPhone.State.Should().Be(PhoneState.SignedOut);
        this.ringlyPhone.Extension.Should().BeNull();
        this.callClientMock.Verify(client => client.UnregisterAsync(), Times.Once);
    }

    [Fact]
    public async Task ShouldSayWhenTheServerIsLostAndWhenItIsBackAsync()
    {
        // given
        await this.SignInAsync();

        // when
        this.Raise(CallClientEventTypes.RegistrationLost, new CallHandle());
        string? lostMessage = this.ringlyPhone.ErrorMessage;
        this.Raise(CallClientEventTypes.Registered, new CallHandle());

        // then
        lostMessage.Should().NotBeNullOrEmpty();
        this.ringlyPhone.ErrorMessage.Should().BeNull();
        this.ringlyPhone.IsReady.Should().BeTrue();
    }
}
