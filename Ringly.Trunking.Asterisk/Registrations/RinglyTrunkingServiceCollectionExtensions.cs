using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Ringly.Trunking.Asterisk.Brokers;
using Ringly.Trunking.Asterisk.Services.Foundations.Trunks;
using Ringly.Trunking.Asterisk.Services.Monitoring.SpendAlerts;

namespace Microsoft.Extensions.DependencyInjection;

public static class RinglyTrunkingServiceCollectionExtensions
{
    public static IServiceCollection AddRinglyTrunking(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<SipTrunkOptions>(configuration);

        return AddRinglyTrunkingServices(services);
    }

    public static IServiceCollection AddRinglyTrunking(
        this IServiceCollection services,
        Action<SipTrunkOptions> configureOptions)
    {
        services.Configure(configureOptions);

        return AddRinglyTrunkingServices(services);
    }

    // Checks every trunk on a timer and tells the notifier when one passes its limits. Register
    // your own ITrunkSpendAlertNotifier to be paged; the default one only writes to the log.
    public static IServiceCollection AddRinglyTrunkSpendAlerts(
        this IServiceCollection services,
        Action<TrunkSpendAlertOptions>? configureOptions = null)
    {
        services.Configure(configureOptions ?? (_ => { }));
        services.TryAddSingleton<ITrunkSpendAlertNotifier, LoggingTrunkSpendAlertNotifier>();
        services.TryAddSingleton<ITrunkSpendAlertService, TrunkSpendAlertService>();
        services.AddHostedService<TrunkSpendAlertBackgroundService>();

        return services;
    }

    private static IServiceCollection AddRinglyTrunkingServices(IServiceCollection services)
    {
        services.AddOptions<SipTrunkOptions>()
            .Validate(
                options => Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out Uri? baseUrl)
                    && (baseUrl.Scheme == Uri.UriSchemeHttp || baseUrl.Scheme == Uri.UriSchemeHttps),
                "Ringly: trunking BaseUrl must be a full address, such as http://localhost:8088.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.Username),
                "Ringly: trunking Username is missing. It is the ARI user from ari.conf.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.Password),
                "Ringly: trunking Password is missing. It is the ARI user's password from ari.conf.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.StasisAppName),
                "Ringly: trunking StasisAppName is missing. It is the name your dialplan passes to Stasis().")
            .ValidateOnStart();

        services.AddLogging();
        services.TryAddSingleton<ILoggingBroker, LoggingBroker>();

        // One per process: it holds its own ARI WebSocket.
        services.TryAddSingleton<ISipTrunkBroker, SipTrunkBroker>();
        services.TryAddScoped<ISipTrunkFoundationService, SipTrunkFoundationService>();

        return services;
    }
}
