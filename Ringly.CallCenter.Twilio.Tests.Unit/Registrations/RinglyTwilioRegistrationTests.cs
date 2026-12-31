using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Ringly.Abstractions;
using Ringly.CallCenter.Abstractions;
using Ringly.CallCenter.Twilio.Services.Foundations.Queues;
using Ringly.Twilio.Brokers;
using Ringly.Twilio.Controllers;
using Ringly.Twilio.Services.Foundations.CallSessions;

namespace Ringly.CallCenter.Twilio.Tests.Unit.Registrations;

public class RinglyTwilioRegistrationTests
{
    [Fact]
    public void ShouldResolveEveryServiceFromOneRegistration()
    {
        // given
        var services = new ServiceCollection();

        // when
        services.AddRinglyTwilio(SetValidOptions)
            .UseInMemoryStores()
            .AddCallCenter();

        // then
        using ServiceProvider provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

        using IServiceScope scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<ICallProvider>()
            .Should().BeOfType<TwilioCallProvider>();

        scope.ServiceProvider.GetRequiredService<ICallCenterProvider>()
            .Should().BeOfType<TwilioCallCenterProvider>();
    }

    [Fact]
    public void ShouldNameEverySettingThatIsMissing()
    {
        // given
        var services = new ServiceCollection();
        services.AddRinglyTwilio(options => { }).AddCallCenter();
        using ServiceProvider provider = services.BuildServiceProvider();

        // when
        Action readOptions = () => _ = provider.GetRequiredService<IOptions<TwilioOptions>>().Value;

        // then
        readOptions.Should().Throw<OptionsValidationException>()
            .Which.Failures.Should().SatisfyRespectively(
                failure => failure.Should().Contain("AccountSid"),
                failure => failure.Should().Contain("AuthToken"),
                failure => failure.Should().Contain("DefaultCallerId"),
                failure => failure.Should().Contain("WorkspaceSid"));
    }

    [Fact]
    public void ShouldCheckWebhooksWithTheAccountTokenByDefault()
    {
        // given
        var services = new ServiceCollection();

        // when
        services.AddRinglyTwilio(SetValidOptions);

        // then
        using ServiceProvider provider = services.BuildServiceProvider();

        provider.GetRequiredService<IOptions<TwilioWebhookOptions>>().Value.AuthToken
            .Should().Be("token");
    }

    private static void SetValidOptions(TwilioOptions options)
    {
        options.AccountSid = "AC0";
        options.AuthToken = "token";
        options.DefaultCallerId = "+15005550006";
        options.WorkspaceSid = "WS0";
    }
}
