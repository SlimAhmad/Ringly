using Microsoft.Extensions.DependencyInjection.Extensions;
using Ringly.Client;
using Ringly.Client.Audio;
using Ringly.Client.Avalonia;

namespace Microsoft.Extensions.DependencyInjection;

public static class RinglyAvaloniaPhoneBuilderExtensions
{
    // Updates the screen on Avalonia's own thread, and on Android routes calls to the earpiece,
    // headset or loudspeaker. Android and iPhone apps have to ask for the microphone from their own
    // code: pass that as requestMicrophoneAsync.
    public static RinglyPhoneBuilder UseAvalonia(
        this RinglyPhoneBuilder builder, Func<Task<bool>>? requestMicrophoneAsync = null)
    {
        builder.Services.Replace(ServiceDescriptor.Singleton<IPhonePlatform>(
            new AvaloniaPhonePlatform(requestMicrophoneAsync)));

        return builder;
    }
}
