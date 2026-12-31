using System.Diagnostics;
using FluentAssertions;

namespace Ringly.Client.Tests.Acceptance;

public partial class RinglyPhoneTests
{
    [Fact]
    public async Task ShouldSayThatThePasswordIsWrongAsync()
    {
        // given
        await using TestPhone phone = CreatePhone();

        // when
        bool isSignedIn = await phone.Phone.SignInAsync("1003", "wrong");

        // then
        isSignedIn.Should().BeFalse();
        phone.Phone.IsSignedOut.Should().BeTrue();
        phone.Phone.ErrorMessage.Should().Contain("extension or password is wrong");

        // and then the right one still works
        await phone.SignInAsync("1003");
    }

    [Theory]
    [InlineData("ws://localhost:8099/ws")]
    [InlineData("localhost:5999")]
    public async Task ShouldSayThatTheServerDoesNotAnswerAsync(string server)
    {
        // given
        await using TestPhone phone = CreatePhone(server: server);
        var stopwatch = Stopwatch.StartNew();

        // when
        bool isSignedIn = await phone.Phone.SignInAsync("1003", GetPassword("1003"));

        // then
        isSignedIn.Should().BeFalse();
        phone.Phone.ErrorMessage.Should().Contain("didn't answer");
        stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(20));
    }
}
