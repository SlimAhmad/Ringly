using Microsoft.Extensions.DependencyInjection.Extensions;
using Ringly.AiAgent.Abstractions;
using Ringly.AiAgent.Twilio;
using Ringly.AiAgent.Twilio.Services;
using Ringly.Twilio.Registrations;

namespace Microsoft.Extensions.DependencyInjection;

public static class RinglyAiAgentTwilioBuilderExtensions
{
    // TResponder is where your own language model answers what the caller said.
    public static RinglyTwilioBuilder AddAiAgent<TResponder>(
        this RinglyTwilioBuilder builder,
        Action<ConversationRelayOptions> configureOptions)
            where TResponder : class, IAiAgentResponder
    {
        builder.Services.Configure(configureOptions);
        builder.Services.TryAddSingleton<IAiAgentResponder, TResponder>();
        builder.Services.TryAddSingleton<TwilioConversationRelayProvider>();

        builder.Services.TryAddSingleton<IAiVoiceAgentProvider>(serviceProvider =>
            serviceProvider.GetRequiredService<TwilioConversationRelayProvider>());

        return builder;
    }
}
