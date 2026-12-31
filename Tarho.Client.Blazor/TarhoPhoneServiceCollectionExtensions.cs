using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Tarho.Client;
using Tarho.Client.Abstractions;
using Tarho.Client.Blazor;

namespace Microsoft.Extensions.DependencyInjection;

public static class TarhoPhoneServiceCollectionExtensions
{
    // Registers ITarhoPhone, a phone in the visitor's browser. Works in Blazor WebAssembly and
    // Blazor Server, one phone for each open page.
    public static IServiceCollection AddTarhoPhone(
        this IServiceCollection services, Action<TarhoPhoneOptions> configure)
    {
        services.AddOptions<TarhoPhoneOptions>()
            .Configure(configure)
            .Validate(
                options => options.Server.StartsWith("wss://", StringComparison.OrdinalIgnoreCase)
                    || options.Server.StartsWith("ws://", StringComparison.OrdinalIgnoreCase),
                "Tarho: set Server to the phone server's web socket, as the browser reaches it, for "
                    + "example \"wss://calls.example.com/ws\".");

        services.TryAddScoped<BrowserPhone>();
        services.TryAddScoped<ICallClient, BrowserCallClient>();
        services.TryAddScoped<IPhonePlatform, BrowserPhonePlatform>();
        services.TryAddScoped<IRingtonePlayer, BrowserRingtonePlayer>();

        services.TryAddScoped<ITarhoPhone>(provider => new TarhoPhone(
            provider.GetRequiredService<ICallClient>(),
            provider.GetRequiredService<IPhonePlatform>(),
            provider.GetRequiredService<IOptions<TarhoPhoneOptions>>().Value.PlayRingtones
                ? provider.GetRequiredService<IRingtonePlayer>()
                : null,
            provider.GetService<ILogger<TarhoPhone>>()));

        return services;
    }
}
