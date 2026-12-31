using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Tarho.AiAgent.Abstractions;
using Tarho.AiAgent.Twilio.Services;

namespace Tarho.AiAgent.Twilio.Tests.Unit.Registrations;

public class TarhoAiAgentRegistrationTests
{
    [Fact]
    public void ShouldShareOneProviderBetweenTheContractAndTheMiddleware()
    {
        // given
        var services = new ServiceCollection();

        // when
        services.AddTarhoTwilio(options =>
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
