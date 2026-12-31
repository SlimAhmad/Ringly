using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Ringly.Abstractions;
using Ringly.Asterisk.Brokers;
using Ringly.Asterisk.Registrations;
using Ringly.Asterisk.Services.Foundations.CallSessions;
using Ringly.Asterisk.Services.Foundations.SipEndpoints;
using Ringly.Asterisk.Services.Processings.Provisioning;

namespace Microsoft.Extensions.DependencyInjection;

public static class RinglyAsteriskServiceCollectionExtensions
{
    public static RinglyAsteriskBuilder AddRinglyAsterisk(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<AsteriskOptions>(configuration);

        return AddRinglyAsteriskServices(services);
    }

    public static RinglyAsteriskBuilder AddRinglyAsterisk(
        this IServiceCollection services,
        Action<AsteriskOptions> configureOptions)
    {
        services.Configure(configureOptions);

        return AddRinglyAsteriskServices(services);
    }

    private static RinglyAsteriskBuilder AddRinglyAsteriskServices(IServiceCollection services)
    {
        AddOptionsChecks(services);

        services.AddLogging();
        services.TryAddSingleton<ILoggingBroker, LoggingBroker>();

        // One per process: it holds the ARI WebSocket and the AMI connection.
        services.TryAddSingleton<IAsteriskBroker, AsteriskBroker>();

        services.TryAddScoped<
            IAsteriskSipEndpointConfigFoundationService,
            AsteriskSipEndpointConfigFoundationService>();

        services.TryAddScoped<ICallProvisioningService, CallProvisioningService>();
        services.TryAddScoped<ICallProvider, AsteriskCallFoundationService>();

        return new RinglyAsteriskBuilder(services);
    }

    private static void AddOptionsChecks(IServiceCollection services)
    {
        services.AddOptions<AsteriskOptions>()
            .Validate(
                options => Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out Uri? baseUrl)
                    && (baseUrl.Scheme == Uri.UriSchemeHttp || baseUrl.Scheme == Uri.UriSchemeHttps),
                "Ringly: Asterisk BaseUrl must be a full address, such as http://localhost:8088.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.Username),
                "Ringly: Asterisk Username is missing. It is the ARI user from ari.conf.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.Password),
                "Ringly: Asterisk Password is missing. It is the ARI user's password from ari.conf.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.StasisAppName),
                "Ringly: Asterisk StasisAppName is missing. It is the name your dialplan passes to Stasis().")
            .ValidateOnStart();
    }
}
