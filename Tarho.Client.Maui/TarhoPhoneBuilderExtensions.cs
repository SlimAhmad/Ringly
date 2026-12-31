using Microsoft.Extensions.DependencyInjection.Extensions;
using Tarho.Client;
using Tarho.Client.Audio;
using Tarho.Client.Maui;

namespace Microsoft.Extensions.DependencyInjection;

public static class TarhoMauiPhoneBuilderExtensions
{
    // Updates the screen on MAUI's main thread, asks for the microphone, and on Android routes calls
    // to the earpiece, headset or loudspeaker.
    public static TarhoPhoneBuilder UseMaui(this TarhoPhoneBuilder builder)
    {
        builder.Services.Replace(ServiceDescriptor.Singleton<IPhonePlatform, MauiPhonePlatform>());

        return builder;
    }
}
