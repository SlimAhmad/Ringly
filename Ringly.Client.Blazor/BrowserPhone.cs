using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;

namespace Ringly.Client.Blazor;

// The phone in wwwroot/ringly-phone.js. It is loaded on first use, because nothing can run in the
// browser while a page is prerendered.
internal class BrowserPhone : IAsyncDisposable
{
    private const string ModulePath = "./_content/Ringly.Client.Blazor/ringly-phone.js";

    private readonly IJSRuntime jsRuntime;
    private readonly RinglyPhoneOptions options;
    private DotNetObjectReference<BrowserPhone>? reference;
    private Task<IJSObjectReference>? phone;

    public BrowserPhone(IJSRuntime jsRuntime, IOptions<RinglyPhoneOptions> options)
    {
        this.jsRuntime = jsRuntime;
        this.options = options.Value;
    }

    public event Action<BrowserPhoneEvent>? EventReceived;

    // Called by the browser.
    [JSInvokable]
    public void HandleEvent(
        string eventType, string callId, string remoteExtension, bool includesVideo, string reason) =>
            this.EventReceived?.Invoke(
                new BrowserPhoneEvent(eventType, callId, remoteExtension, includesVideo, reason));

    // The token turns off Blazor Server's one minute limit: people may take longer than that to
    // allow the microphone. The script has limits of its own.
    public async ValueTask InvokeAsync(string method, params object?[] arguments)
    {
        IJSObjectReference loadedPhone = await this.GetPhoneAsync();
        await loadedPhone.InvokeVoidAsync(method, CancellationToken.None, arguments);
    }

    public async ValueTask<TResult> InvokeAsync<TResult>(string method, params object?[] arguments)
    {
        IJSObjectReference loadedPhone = await this.GetPhoneAsync();

        return await loadedPhone.InvokeAsync<TResult>(method, CancellationToken.None, arguments);
    }

    public ValueTask AttachVideoAsync(ElementReference element, bool isLocal) =>
        this.InvokeAsync("attachVideo", element, isLocal);

    public async ValueTask DisposeAsync()
    {
        if (this.phone is null)
        {
            return;
        }

        try
        {
            IJSObjectReference loadedPhone = await this.phone;
            await loadedPhone.InvokeVoidAsync("dispose");
            await loadedPhone.DisposeAsync();
        }
        catch (Exception exception)
            when (exception is JSException or JSDisconnectedException or OperationCanceledException)
        {
            // The page is gone, and its phone with it.
        }
        finally
        {
            this.reference?.Dispose();
        }
    }

    // A failed download is tried again on the next use.
    private Task<IJSObjectReference> GetPhoneAsync() =>
        this.phone is null or { IsFaulted: true } or { IsCanceled: true }
            ? this.phone = this.LoadPhoneAsync()
            : this.phone;

    private async Task<IJSObjectReference> LoadPhoneAsync()
    {
        await using IJSObjectReference module =
            await this.jsRuntime.InvokeAsync<IJSObjectReference>("import", ModulePath);

        this.reference ??= DotNetObjectReference.Create(this);

        return await module.InvokeAsync<IJSObjectReference>("createPhone", this.reference, new
        {
            server = this.options.Server,
            iceServers = this.options.IceServerUrls.Select(url => this.CreateIceServer(url))
        });
    }

    // Browsers refuse a user name on a STUN server's address, and null as a user name.
    private Dictionary<string, string> CreateIceServer(string url)
    {
        var iceServer = new Dictionary<string, string> { ["urls"] = url };

        if (url.StartsWith("turn", StringComparison.OrdinalIgnoreCase))
        {
            iceServer["username"] = this.options.IceServerUsername ?? string.Empty;
            iceServer["credential"] = this.options.IceServerCredential ?? string.Empty;
        }

        return iceServer;
    }
}
