using Microsoft.Extensions.DependencyInjection.Extensions;
using Ringly.Client;
using Ringly.Client.Audio;
using Ringly.Client.Maui;

namespace Microsoft.Extensions.DependencyInjection;

public static class RinglyMauiPhoneBuilderExtensions
{
    // Updates the screen on MAUI's main thread, asks for the microphone, and on Android routes calls
    // to the earpiece, headset or loudspeaker.
    public static RinglyPhoneBuilder UseMaui(this RinglyPhoneBuilder builder)
    {
        builder.Services.Replace(ServiceDescriptor.Singleton<IPhonePlatform, MauiPhonePlatform>());

        return builder;
    }
}
