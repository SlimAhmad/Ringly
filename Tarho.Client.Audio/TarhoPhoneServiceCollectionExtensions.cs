using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Tarho.Client;
using Tarho.Client.Abstractions;
using Tarho.Client.Audio;
using Tarho.Client.SipSorcery;
using SIPSorceryMedia.Abstractions;

namespace Microsoft.Extensions.DependencyInjection;

public static class TarhoPhoneServiceCollectionExtensions
{
    // Registers ITarhoPhone, a phone with the device's own microphone and speaker.
    public static TarhoPhoneBuilder AddTarhoPhone(
        this IServiceCollection services, Action<TarhoPhoneOptions> configure)
    {
        services.AddOptions<TarhoPhoneOptions>()
            .Configure(configure)
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.Server),
                "Tarho: set Server to where the phone server listens, for example "
                    + "\"wss://calls.example.com/ws\".");

        services.AddOptions<SipSorceryCallOptions>().Configure<IOptions<TarhoPhoneOptions>>(
            (callOptions, phoneOptions) =>
            {
                callOptions.RegistrarHost = phoneOptions.Value.Server;
                callOptions.IceServerUrls = phoneOptions.Value.IceServerUrls;
                callOptions.IceServerUsername = phoneOptions.Value.IceServerUsername;
                callOptions.IceServerCredential = phoneOptions.Value.IceServerCredential;
            });

        services.TryAddSingleton(provider => new PhoneAudioEndPoint(
            provider.GetService<IOptions<PhoneAudioOptions>>(),
            provider.GetService<ILogger<PhoneAudioEndPoint>>()));

        services.TryAddSingleton<IAudioSource>(provider => provider.GetRequiredService<PhoneAudioEndPoint>());
        services.TryAddSingleton<IAudioSink>(provider => provider.GetRequiredService<PhoneAudioEndPoint>());
        services.TryAddSingleton<IRingtonePlayer, RingtonePlayer>();
        services.TryAddSingleton<IPhonePlatform, DefaultPhonePlatform>();
        services.TryAddSingleton<ICallClient>(CreateCallClient);

        services.TryAddSingleton<ITarhoPhone>(provider => new TarhoPhone(
            provider.GetRequiredService<ICallClient>(),
            provider.GetRequiredService<IPhonePlatform>(),
            provider.GetRequiredService<IOptions<TarhoPhoneOptions>>().Value.PlayRingtones
                ? provider.GetRequiredService<IRingtonePlayer>()
                : null,
            provider.GetService<ILogger<TarhoPhone>>()));

        return new TarhoPhoneBuilder(services);
    }

    public static TarhoPhoneBuilder ConfigureAudio(
        this TarhoPhoneBuilder builder, Action<PhoneAudioOptions> configure)
    {
        builder.Services.Configure(configure);

        return builder;
    }

    // Built by hand so that a camera, which this package doesn't have, stays optional: register an
    // IVideoSource and IVideoSink to add one.
    private static SipSorceryCallClient CreateCallClient(IServiceProvider provider)
    {
        if (provider.GetService<ILoggerFactory>() is ILoggerFactory loggerFactory)
        {
            SIPSorcery.LogFactory.Set(loggerFactory);
        }

        return new SipSorceryCallClient(
            provider.GetRequiredService<IOptions<SipSorceryCallOptions>>(),
            provider.GetRequiredService<IAudioSource>(),
            provider.GetRequiredService<IAudioSink>(),
            provider.GetService<IVideoSource>(),
            provider.GetService<IVideoSink>());
    }
}
