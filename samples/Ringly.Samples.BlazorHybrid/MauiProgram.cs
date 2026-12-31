using Microsoft.Extensions.Logging;
using Ringly.Samples.BlazorHybrid.Brokers.Apis;
using Ringly.Samples.BlazorHybrid.ViewServices.Agents;
using Ringly.Samples.BlazorHybrid.ViewServices.Calls;
using Ringly.Samples.BlazorHybrid.ViewServices.Departments;
using Ringly.Samples.BlazorHybrid.ViewServices.Recordings;
using Ringly.Samples.BlazorHybrid.ViewServices.Support;
using Shiny;
using SIPSorceryMedia.Abstractions;
#if WINDOWS
using Ringly.Samples.Maui.Platforms.Windows;
#elif ANDROID
using Ringly.Samples.Maui.Platforms.Android;
#endif

namespace Ringly.Samples.BlazorHybrid;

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
            });

        builder.Services.AddMauiBlazorWebView();
        builder.Services.AddTransient<MainPage>();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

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

        // Ringly.Samples.WebApi, on the same computer.
        builder.Services.Configure<SupportApiOptions>(options =>
            options.BaseUrl = $"http://{ServerHost}:5000");

        builder.Services.AddSingleton<ISupportApiBroker, SupportApiBroker>();
        builder.Services.AddSingleton<ISupportViewService, SupportViewService>();

        builder.Services.AddSingleton<IQueueApiBroker, QueueApiBroker>();
        builder.Services.AddSingleton<IDepartmentsViewService, DepartmentsViewService>();

        builder.Services.AddSingleton<IAgentConsoleApiBroker, AgentConsoleApiBroker>();
        builder.Services.AddSingleton<IAgentConsoleViewService, AgentConsoleViewService>();

        builder.Services.AddSingleton<IRecordingApiBroker, RecordingApiBroker>();
        builder.Services.AddSingleton<IRecordingViewService, RecordingViewService>();

        builder.Services.AddSingleton<ICallViewService, CallViewService>();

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

    // A camera to send from and a decoder for what arrives, from the MAUI sample. Ringly picks them
    // up by itself.
    private static void AddVideo(IServiceCollection services)
    {
#if WINDOWS
        services.AddSingleton<CustomWindowsVideoEndPoint>();

        services.AddSingleton<IVideoSource>(provider =>
            provider.GetRequiredService<CustomWindowsVideoEndPoint>());

        services.AddSingleton<IVideoSink>(provider =>
            provider.GetRequiredService<CustomWindowsVideoEndPoint>());

        services.AddSingleton<IVideoFramePreviewSource, WindowsVideoFramePreviewSource>();
#elif ANDROID
        services.AddSingleton<AndroidCameraXVideoEndPoint>();

        services.AddSingleton<IAndroidVideoCaptureEndPoint>(provider =>
            provider.GetRequiredService<AndroidCameraXVideoEndPoint>());

        services.AddSingleton<IVideoSource>(provider =>
            provider.GetRequiredService<AndroidCameraXVideoEndPoint>());

        services.AddSingleton<IVideoSink>(provider =>
            provider.GetRequiredService<AndroidCameraXVideoEndPoint>());

        services.AddSingleton<IVideoFramePreviewSource, AndroidVideoFramePreviewSource>();
#endif
    }
}
