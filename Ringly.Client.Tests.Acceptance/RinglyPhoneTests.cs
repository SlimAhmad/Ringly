using Microsoft.Extensions.Options;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Ringly.Client.Audio;
using SIPSorceryMedia.Abstractions;

namespace Ringly.Client.Tests.Acceptance;

// Calls through the Asterisk in docker/, which has to be running.
[CollectionDefinition(nameof(RinglyPhoneTests), DisableParallelization = true)]
[Collection(nameof(RinglyPhoneTests))]
public partial class RinglyPhoneTests
{
    private const string WebSocketServer = "ws://localhost:8088/ws";
    private const string UdpServer = "localhost:5060";
    private const double CallerTone = 440;
    private const double ReceiverTone = 700;

    // SIPSorcery keeps one logger factory for the whole process, so no phone may dispose of it.
    private static readonly ILoggerFactory SharedLoggerFactory =
        LoggerFactory.Create(logging => logging.AddConsole().SetMinimumLevel(LogLevel.Information));

    private static TestPhone CreatePhone(
        double tone = CallerTone,
        string server = WebSocketServer,
        AudioCodecsEnum? codec = null)
    {
        var devices = new ToneDevices(tone);
        var services = new ServiceCollection();
        services.AddSingleton(SharedLoggerFactory);

        services.AddSingleton(_ =>
        {
            // Noise reduction takes a steady tone for noise and removes it.
            var endPoint = new PhoneAudioEndPoint(
                devices, Options.Create(new PhoneAudioOptions { EchoCancelling = false }));

            if (codec is AudioCodecsEnum onlyCodec)
            {
                endPoint.RestrictFormats(format => format.Codec == onlyCodec);
            }

            return endPoint;
        });

        services.AddRinglyPhone(options =>
        {
            options.Server = server;
            options.PlayRingtones = false;
        });

        return new TestPhone(services.BuildServiceProvider(), devices);
    }

    private static async Task WaitForAsync(Func<bool> condition, string description)
    {
        for (int attempt = 0; attempt < 100; attempt++)
        {
            if (condition())
            {
                return;
            }

            await Task.Delay(100);
        }

        condition().Should().BeTrue(description);
    }

    private static string GetPassword(string extension) => $"ringly-dev-{extension}";

    private sealed class TestPhone : IAsyncDisposable
    {
        private readonly ServiceProvider serviceProvider;

        public TestPhone(ServiceProvider serviceProvider, ToneDevices devices)
        {
            this.serviceProvider = serviceProvider;
            this.Devices = devices;
            this.Phone = serviceProvider.GetRequiredService<IRinglyPhone>();
        }

        public IRinglyPhone Phone { get; }
        public ToneDevices Devices { get; }

        public async Task SignInAsync(string extension)
        {
            bool isSignedIn = await this.Phone.SignInAsync(extension, GetPassword(extension));
            isSignedIn.Should().BeTrue(this.Phone.ErrorMessage);
        }

        public async ValueTask DisposeAsync()
        {
            await this.Phone.SignOutAsync();
            await Task.Delay(300);
            await this.serviceProvider.DisposeAsync();
        }
    }
}
