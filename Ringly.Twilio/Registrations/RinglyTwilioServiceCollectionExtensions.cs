using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Ringly.Abstractions;
using Ringly.Twilio.Brokers;
using Ringly.Twilio.Controllers;
using Ringly.Twilio.Events;
using Ringly.Twilio.Registrations;
using Ringly.Twilio.Security;
using Ringly.Twilio.Services.Foundations.CallSessions;

namespace Microsoft.Extensions.DependencyInjection;

public static class RinglyTwilioServiceCollectionExtensions
{
    public static RinglyTwilioBuilder AddRinglyTwilio(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<TwilioOptions>(configuration);

        return AddRinglyTwilioServices(services);
    }

    public static RinglyTwilioBuilder AddRinglyTwilio(
        this IServiceCollection services,
        Action<TwilioOptions> configureOptions)
    {
        services.Configure(configureOptions);

        return AddRinglyTwilioServices(services);
    }

    private static RinglyTwilioBuilder AddRinglyTwilioServices(IServiceCollection services)
    {
        AddOptionsChecks(services);

        services.AddLogging();
        services.TryAddSingleton<ILoggingBroker, LoggingBroker>();
        services.TryAddSingleton<ITwilioBroker, TwilioBroker>();
        services.TryAddScoped<ICallProvider, TwilioCallProvider>();
        services.TryAddSingleton<ITwilioSignatureValidator, TwilioSignatureValidator>();
        services.TryAddSingleton<ITwilioCallEventStream, TwilioCallEventStream>();

        return new RinglyTwilioBuilder(services);
    }

    private static void AddOptionsChecks(IServiceCollection services)
    {
        services.AddOptions<TwilioOptions>()
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.AccountSid),
                "Ringly: Twilio AccountSid is missing. It is on the Twilio Console's home page.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.AuthToken),
                "Ringly: Twilio AuthToken is missing. It is on the Twilio Console's home page.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.DefaultCallerId),
                "Ringly: Twilio DefaultCallerId is missing. It is a number your Twilio account owns.")
            .ValidateOnStart();

        // Twilio signs its webhooks with the account's own token, so it only has to be set once.
        services.AddOptions<TwilioWebhookOptions>()
            .PostConfigure<IOptions<TwilioOptions>>((webhookOptions, twilioOptions) =>
            {
                if (string.IsNullOrEmpty(webhookOptions.AuthToken))
                {
                    webhookOptions.AuthToken = twilioOptions.Value.AuthToken;
                }
            });
    }
}
