using FluentAssertions;

namespace Ringly.Client.Blazor.Tests.Acceptance;

// Calls between two browsers through the Asterisk in docker/, which has to be running.
public class BrowserPhoneTests : IClassFixture<BrowserFixture>
{
    private readonly BrowserFixture browser;

    public BrowserPhoneTests(BrowserFixture browser) =>
        this.browser = browser;

    [Fact]
    public async Task ShouldSignInAfterAWrongPasswordAndSignOutAsync()
    {
        // given
        await using PhonePage phone = await this.browser.OpenPhoneAsync();

        // when, then
        await phone.SignInAsync("1003", password: "wrong");
        await phone.ExpectTextAsync("error", "Couldn't sign in. The extension or password is wrong.");
        await phone.ExpectStateAsync(PhoneState.SignedOut);
        await phone.SignInAsync("1003");
        await phone.ExpectStateAsync(PhoneState.Ready);
        await phone.ExpectTextAsync("error", string.Empty);
        await phone.ClickAsync("sign-out");
        await phone.ExpectStateAsync(PhoneState.SignedOut);
    }

    [Fact]
    public async Task ShouldCarrySoundBothWaysMuteAndEndAsync()
    {
        // given
        await using PhonePage caller = await this.OpenSignedInPhoneAsync("1003");
        await using PhonePage receiver = await this.OpenSignedInPhoneAsync("1004");

        // when
        await CallAndAnswerAsync(caller, receiver, includeVideo: false);

        // then
        await WaitForSoundAsync(caller);
        await WaitForSoundAsync(receiver);
        await caller.ClickAsync("key");
        await caller.ExpectTextAsync("error", string.Empty);
        await caller.ClickAsync("mute");
        await Task.Delay(1000);
        (await receiver.MeasureSoundAsync()).Should().BeLessThan(0.0001);
        await caller.ClickAsync("mute");
        await WaitForSoundAsync(receiver);
        await receiver.ClickAsync("hang-up");
        await caller.ExpectStateAsync(PhoneState.Ready);
        await receiver.ExpectStateAsync(PhoneState.Ready);
        await caller.ExpectTextAsync("error", string.Empty);
    }

    [Fact]
    public async Task ShouldCarryVideoBothWaysAsync()
    {
        // given
        await using PhonePage caller = await this.OpenSignedInPhoneAsync("1003");
        await using PhonePage receiver = await this.OpenSignedInPhoneAsync("1004");

        // when
        await CallAndAnswerAsync(caller, receiver, includeVideo: true);

        // then
        await caller.ExpectVideoPlaysAsync();
        await receiver.ExpectVideoPlaysAsync();
        await caller.ClickAsync("hang-up");
        await receiver.ExpectStateAsync(PhoneState.Ready);
    }

    [Fact]
    public async Task ShouldCancelDeclineAndCallAgainAsync()
    {
        // given
        await using PhonePage caller = await this.OpenSignedInPhoneAsync("1003");
        await using PhonePage receiver = await this.OpenSignedInPhoneAsync("1004");

        // when, then
        await caller.CallAsync("*1004");
        await receiver.ExpectStateAsync(PhoneState.Ringing);
        await caller.ClickAsync("hang-up");
        await receiver.ExpectStateAsync(PhoneState.Ready);
        await caller.ExpectStateAsync(PhoneState.Ready);
        await caller.ExpectTextAsync("error", string.Empty);
        await caller.CallAsync("*1004");
        await receiver.ExpectStateAsync(PhoneState.Ringing);
        await receiver.ClickAsync("hang-up");
        await caller.ExpectTextAsync("error", "*1004 didn't answer.");
        await caller.ExpectStateAsync(PhoneState.Ready);
        await CallAndAnswerAsync(caller, receiver, includeVideo: false);
    }

    [Fact]
    public async Task ShouldExplainARefusedMicrophoneAsync()
    {
        // given
        await using PhonePage phone = await this.browser.OpenPhoneAsync(allowMicrophone: false);
        await phone.SignInAsync("1003");
        await phone.ExpectStateAsync(PhoneState.Ready);

        // when
        await phone.CallAsync("600");

        // then
        await phone.ExpectTextAsync(
            "error", "Calls need the microphone. Allow it in the settings of this device or browser.");

        await phone.ExpectStateAsync(PhoneState.Ready);
    }

    private async Task<PhonePage> OpenSignedInPhoneAsync(string extension)
    {
        PhonePage phone = await this.browser.OpenPhoneAsync();
        await phone.SignInAsync(extension);
        await phone.ExpectStateAsync(PhoneState.Ready);

        return phone;
    }

    private static async Task CallAndAnswerAsync(PhonePage caller, PhonePage receiver, bool includeVideo)
    {
        await caller.CallAsync("*1004", includeVideo);
        await receiver.ExpectStateAsync(PhoneState.Ringing);
        await receiver.ExpectTextAsync("remote", "1003");
        await receiver.ExpectTextAsync("video", includeVideo.ToString());
        await receiver.ClickAsync("answer");
        await receiver.ExpectStateAsync(PhoneState.InCall);
        await caller.ExpectStateAsync(PhoneState.InCall);
    }

    private static async Task WaitForSoundAsync(PhonePage phone)
    {
        double loudness = 0;

        for (int attempt = 0; attempt < 10 && loudness < 0.001; attempt++)
        {
            loudness = await phone.MeasureSoundAsync();
        }

        loudness.Should().BeGreaterThan(0.001);
    }
}
