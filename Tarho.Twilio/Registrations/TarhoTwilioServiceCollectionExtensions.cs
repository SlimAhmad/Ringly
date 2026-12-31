using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Tarho.Abstractions;
using Tarho.Twilio.Brokers;
using Tarho.Twilio.Controllers;
using Tarho.Twilio.Events;
using Tarho.Twilio.Registrations;
using Tarho.Twilio.Security;
using Tarho.Twilio.Services.Foundations.CallSessions;

namespace Microsoft.Extensions.DependencyInjection;

public static class TarhoTwilioServiceCollectionExtensions
{
    public static TarhoTwilioBuilder AddTarhoTwilio(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<TwilioOptions>(configuration);

        return AddTarhoTwilioServices(services);
    }

    public static TarhoTwilioBuilder AddTarhoTwilio(
        this IServiceCollection services,
        Action<TwilioOptions> configureOptions)
    {
        services.Configure(configureOptions);

        return AddTarhoTwilioServices(services);
    }

    private static TarhoTwilioBuilder AddTarhoTwilioServices(IServiceCollection services)
    {
        AddOptionsChecks(services);

        services.AddLogging();
        services.TryAddSingleton<ILoggingBroker, LoggingBroker>();
        services.TryAddSingleton<ITwilioBroker, TwilioBroker>();
        services.TryAddScoped<ICallProvider, TwilioCallProvider>();
        services.TryAddSingleton<ITwilioSignatureValidator, TwilioSignatureValidator>();
        services.TryAddSingleton<ITwilioCallEventStream, TwilioCallEventStream>();

        return new TarhoTwilioBuilder(services);
    }

    private static void AddOptionsChecks(IServiceCollection services)
    {
        services.AddOptions<TwilioOptions>()
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.AccountSid),
                "Tarho: Twilio AccountSid is missing. It is on the Twilio Console's home page.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.AuthToken),
                "Tarho: Twilio AuthToken is missing. It is on the Twilio Console's home page.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.DefaultCallerId),
                "Tarho: Twilio DefaultCallerId is missing. It is a number your Twilio account owns.")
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
