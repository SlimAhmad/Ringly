using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tarho.Abstractions;
using Tarho.Asterisk.Brokers;
using Tarho.Asterisk.Registrations;
using Tarho.Asterisk.Services.Foundations.CallSessions;
using Tarho.Asterisk.Services.Foundations.SipEndpoints;
using Tarho.Asterisk.Services.Processings.Provisioning;

namespace Microsoft.Extensions.DependencyInjection;

public static class TarhoAsteriskServiceCollectionExtensions
{
    public static TarhoAsteriskBuilder AddTarhoAsterisk(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<AsteriskOptions>(configuration);

        return AddTarhoAsteriskServices(services);
    }

    public static TarhoAsteriskBuilder AddTarhoAsterisk(
        this IServiceCollection services,
        Action<AsteriskOptions> configureOptions)
    {
        services.Configure(configureOptions);

        return AddTarhoAsteriskServices(services);
    }

    private static TarhoAsteriskBuilder AddTarhoAsteriskServices(IServiceCollection services)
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

        return new TarhoAsteriskBuilder(services);
    }

    private static void AddOptionsChecks(IServiceCollection services)
    {
        services.AddOptions<AsteriskOptions>()
            .Validate(
                options => Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out Uri? baseUrl)
                    && (baseUrl.Scheme == Uri.UriSchemeHttp || baseUrl.Scheme == Uri.UriSchemeHttps),
                "Tarho: Asterisk BaseUrl must be a full address, such as http://localhost:8088.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.Username),
                "Tarho: Asterisk Username is missing. It is the ARI user from ari.conf.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.Password),
                "Tarho: Asterisk Password is missing. It is the ARI user's password from ari.conf.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.StasisAppName),
                "Tarho: Asterisk StasisAppName is missing. It is the name your dialplan passes to Stasis().")
            .ValidateOnStart();
    }
}
