using Microsoft.Playwright;

namespace Ringly.Client.Blazor.Tests.Acceptance;

// One visitor's page, with the test phone on it.
public sealed class PhonePage : IAsyncDisposable
{
    public const string WatchConnectionsScript = """
        const Connection = window.RTCPeerConnection;
        window.RTCPeerConnection = class extends Connection {
            constructor(...options) { super(...options); window.lastConnection = this; }
        };
        """;

    public const string RefuseMicrophoneScript =
        "navigator.mediaDevices.getUserMedia = async () => { throw new DOMException('', 'NotAllowedError'); };";

    // How loud what arrived was in the last second.
    private const string MeasureSoundScript = """
        async () => {
            const read = async () => [...(await window.lastConnection.getStats()).values()]
                .find(report => report.type === "inbound-rtp" && report.kind === "audio")?.totalAudioEnergy ?? 0;
            const before = await read();
            await new Promise(resolve => setTimeout(resolve, 1000));
            return await read() - before;
        }
        """;

    private readonly IBrowserContext context;
    private readonly IPage page;

    public PhonePage(IBrowserContext context, IPage page)
    {
        this.context = context;
        this.page = page;
    }

    public async Task SignInAsync(string extension, string? password = null)
    {
        await this.page.FillAsync("#extension", extension);
        await this.page.FillAsync("#password", password ?? $"ringly-dev-{extension}");
        await this.ClickAsync("sign-in");
    }

    public async Task CallAsync(string extension, bool includeVideo = false)
    {
        await this.page.FillAsync("#target", extension);
        await this.ClickAsync(includeVideo ? "video-call" : "call");
    }

    public Task ClickAsync(string buttonId) =>
        this.page.Locator($"#{buttonId}").DispatchEventAsync("click");

    public Task ExpectStateAsync(PhoneState state) =>
        this.ExpectTextAsync("state", state.ToString());

    public Task ExpectTextAsync(string elementId, string text)
    {
        return Assertions.Expect(this.page.Locator($"#{elementId}")).ToHaveTextAsync(
            text, new LocatorAssertionsToHaveTextOptions { Timeout = 20_000 });
    }

    public Task<double> MeasureSoundAsync() =>
        this.page.EvaluateAsync<double>(MeasureSoundScript);

    public Task ExpectVideoPlaysAsync()
    {
        return this.page.WaitForFunctionAsync(
            "() => document.querySelector('#remote-video')?.videoWidth > 0"
                + " && document.querySelector('#remote-video').currentTime > 0");
    }

    public ValueTask DisposeAsync() =>
        new(this.context.CloseAsync());
}
