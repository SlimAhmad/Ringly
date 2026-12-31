using Microsoft.Extensions.DependencyInjection.Extensions;
using Tarho.AiAgent.Abstractions;
using Tarho.AiAgent.Twilio;
using Tarho.AiAgent.Twilio.Services;
using Tarho.Twilio.Registrations;

namespace Microsoft.Extensions.DependencyInjection;

public static class TarhoAiAgentTwilioBuilderExtensions
{
    // TResponder is where your own language model answers what the caller said.
    public static TarhoTwilioBuilder AddAiAgent<TResponder>(
        this TarhoTwilioBuilder builder,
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
