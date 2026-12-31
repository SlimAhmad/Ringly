using FluentAssertions;
using Moq;
using Tarho.Client.Abstractions.Models;

namespace Tarho.Client.Tests.Unit;

public partial class TarhoPhoneTests
{
    [Fact]
    public async Task ShouldSignInAsync()
    {
        // given
        var states = new List<PhoneState>();
        this.tarhoPhone.PropertyChanged += (_, _) => states.Add(this.tarhoPhone.State);

        // when
        bool isSignedIn = await this.tarhoPhone.SignInAsync(" 1000 ", "password");

        // then
        isSignedIn.Should().BeTrue();
        states.Should().Equal(PhoneState.SigningIn, PhoneState.Ready);
        this.tarhoPhone.Extension.Should().Be("1000");

        this.callClientMock.Verify(client => client.RegisterAsync(It.Is<SipCredentials>(credentials =>
            credentials.Extension == "1000" && credentials.Password == "password")), Times.Once);
    }

    [Theory]
    [InlineData("", "password")]
    [InlineData("1000", "")]
    public async Task ShouldNotSignInWithoutAnExtensionAndPasswordAsync(string extension, string password)
    {
        // when
        bool isSignedIn = await this.tarhoPhone.SignInAsync(extension, password);

        // then
        isSignedIn.Should().BeFalse();
        this.tarhoPhone.ErrorMessage.Should().NotBeNullOrEmpty();
        this.callClientMock.Verify(client => client.RegisterAsync(It.IsAny<SipCredentials>()), Times.Never);
    }

    [Fact]
    public async Task ShouldSayWhySigningInFailedAsync()
    {
        // given
        this.callClientMock.Setup(client => client.RegisterAsync(It.IsAny<SipCredentials>()))
            .ThrowsAsync(new InvalidOperationException("The extension or password is wrong."));

        // when
        bool isSignedIn = await this.tarhoPhone.SignInAsync("1000", "wrong");

        // then
        isSignedIn.Should().BeFalse();
        this.tarhoPhone.IsSignedOut.Should().BeTrue();
        this.tarhoPhone.ErrorMessage.Should().Contain("The extension or password is wrong.");
    }

    [Fact]
    public async Task ShouldSignOutAsync()
    {
        // given
        await this.SignInAsync();

        // when
        await this.tarhoPhone.SignOutAsync();

        // then
        this.tarhoPhone.State.Should().Be(PhoneState.SignedOut);
        this.tarhoPhone.Extension.Should().BeNull();
        this.callClientMock.Verify(client => client.UnregisterAsync(), Times.Once);
    }

    [Fact]
    public async Task ShouldSayWhenTheServerIsLostAndWhenItIsBackAsync()
    {
        // given
        await this.SignInAsync();

        // when
        this.Raise(CallClientEventTypes.RegistrationLost, new CallHandle());
        string? lostMessage = this.tarhoPhone.ErrorMessage;
        this.Raise(CallClientEventTypes.Registered, new CallHandle());

        // then
        lostMessage.Should().NotBeNullOrEmpty();
        this.tarhoPhone.ErrorMessage.Should().BeNull();
        this.tarhoPhone.IsReady.Should().BeTrue();
    }
}
