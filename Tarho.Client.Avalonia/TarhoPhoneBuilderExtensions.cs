using Microsoft.Extensions.DependencyInjection.Extensions;
using Tarho.Client;
using Tarho.Client.Audio;
using Tarho.Client.Avalonia;

namespace Microsoft.Extensions.DependencyInjection;

public static class TarhoAvaloniaPhoneBuilderExtensions
{
    // Updates the screen on Avalonia's own thread, and on Android routes calls to the earpiece,
    // headset or loudspeaker. Android and iPhone apps have to ask for the microphone from their own
    // code: pass that as requestMicrophoneAsync.
    public static TarhoPhoneBuilder UseAvalonia(
        this TarhoPhoneBuilder builder, Func<Task<bool>>? requestMicrophoneAsync = null)
    {
        builder.Services.Replace(ServiceDescriptor.Singleton<IPhonePlatform>(
            new AvaloniaPhonePlatform(requestMicrophoneAsync)));

        return builder;
    }
}
