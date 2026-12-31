using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ringly.Client;
using Ringly.Client.Abstractions;
using Ringly.Client.Blazor;

namespace Microsoft.Extensions.DependencyInjection;

public static class RinglyPhoneServiceCollectionExtensions
{
    // Registers IRinglyPhone, a phone in the visitor's browser. Works in Blazor WebAssembly and
    // Blazor Server, one phone for each open page.
    public static IServiceCollection AddRinglyPhone(
        this IServiceCollection services, Action<RinglyPhoneOptions> configure)
    {
        services.AddOptions<RinglyPhoneOptions>()
            .Configure(configure)
            .Validate(
                options => options.Server.StartsWith("wss://", StringComparison.OrdinalIgnoreCase)
                    || options.Server.StartsWith("ws://", StringComparison.OrdinalIgnoreCase),
                "Ringly: set Server to the phone server's web socket, as the browser reaches it, for "
                    + "example \"wss://calls.example.com/ws\".");

        services.TryAddScoped<BrowserPhone>();
        services.TryAddScoped<ICallClient, BrowserCallClient>();
        services.TryAddScoped<IPhonePlatform, BrowserPhonePlatform>();
        services.TryAddScoped<IRingtonePlayer, BrowserRingtonePlayer>();

        services.TryAddScoped<IRinglyPhone>(provider => new RinglyPhone(
            provider.GetRequiredService<ICallClient>(),
            provider.GetRequiredService<IPhonePlatform>(),
            provider.GetRequiredService<IOptions<RinglyPhoneOptions>>().Value.PlayRingtones
                ? provider.GetRequiredService<IRingtonePlayer>()
                : null,
            provider.GetService<ILogger<RinglyPhone>>()));

        return services;
    }
}
