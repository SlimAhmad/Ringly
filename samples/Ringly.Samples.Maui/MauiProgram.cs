using Microsoft.Extensions.Logging;
using Shiny;
using SIPSorceryMedia.Abstractions;

namespace Ringly.Samples.Maui;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .UseShinyCamera()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        builder.Logging.AddDebug();

        // The whole phone: signing in, calls, microphone, speaker, echo cancelling and ringtones.
        builder.Services.AddRinglyPhone(options =>
        {
            options.Server = $"ws://{ServerHost}:8088/ws";
            options.IceServerUrls = [$"turn:{ServerHost}:3478"];
            options.IceServerUsername = "ringly";
            options.IceServerCredential = "ringly-dev-turn";
        })
        .UseMaui();

        // Only for video calls. Leave this out for a phone that makes voice calls.
        AddVideo(builder.Services);

        builder.Services.AddSingleton<CallPage>();

        return builder.Build();
    }

    // The computer that runs the docker folder's phone server. An Android emulator reaches that
    // computer at 10.0.2.2. A real phone needs the computer's own address on your network, which
    // docker/update-network-ip.ps1 writes here.
    private static string ServerHost
    {
        get
        {
            // ringly:lan-ip
            const string LanHost = "192.168.1.10";

            return (DeviceInfo.Platform == DevicePlatform.Android, DeviceInfo.DeviceType) switch
            {
                (true, DeviceType.Virtual) => "10.0.2.2",
                (true, _) => LanHost,
                _ => "localhost"
            };
        }
    }

    // A camera to send from and a decoder for what arrives. Ringly picks them up by themselves.
    private static void AddVideo(IServiceCollection services)
    {
#if WINDOWS
        services.AddSingleton<Platforms.Windows.CustomWindowsVideoEndPoint>();

        services.AddSingleton<IVideoSource>(provider =>
            provider.GetRequiredService<Platforms.Windows.CustomWindowsVideoEndPoint>());

        services.AddSingleton<IVideoSink>(provider =>
            provider.GetRequiredService<Platforms.Windows.CustomWindowsVideoEndPoint>());
#elif ANDROID
        // AndroidVideoEndPoint does the same through Shiny's CameraView.
        services.AddSingleton<Platforms.Android.AndroidCameraXVideoEndPoint>();

        services.AddSingleton<Platforms.Android.IAndroidVideoCaptureEndPoint>(provider =>
            provider.GetRequiredService<Platforms.Android.AndroidCameraXVideoEndPoint>());

        services.AddSingleton<IVideoSource>(provider =>
            provider.GetRequiredService<Platforms.Android.AndroidCameraXVideoEndPoint>());

        services.AddSingleton<IVideoSink>(provider =>
            provider.GetRequiredService<Platforms.Android.AndroidCameraXVideoEndPoint>());
#endif
    }
}
