using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Ringly.AiAgent.Abstractions;
using Ringly.AiAgent.Twilio.Services;

namespace Ringly.AiAgent.Twilio.Tests.Unit.Registrations;

public class RinglyAiAgentRegistrationTests
{
    [Fact]
    public void ShouldShareOneProviderBetweenTheContractAndTheMiddleware()
    {
        // given
        var services = new ServiceCollection();

        // when
        services.AddRinglyTwilio(options =>
        {
            options.AccountSid = "AC0";
            options.AuthToken = "token";
            options.DefaultCallerId = "+15005550006";
        })
        .AddAiAgent<EchoResponder>(options => options.WebSocketBaseUrl = "wss://calls.example.com");

        // then
        using ServiceProvider provider = services.BuildServiceProvider(validateScopes: true);

        provider.GetRequiredService<IAiVoiceAgentProvider>()
            .Should().BeSameAs(provider.GetRequiredService<TwilioConversationRelayProvider>());
    }

    private class EchoResponder : IAiAgentResponder
    {
        public ValueTask<string> GetResponseAsync(Guid aiSessionId, string callerText) =>
            ValueTask.FromResult(callerText);
    }
}
