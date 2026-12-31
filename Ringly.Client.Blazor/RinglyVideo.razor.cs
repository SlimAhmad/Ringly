using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Ringly.Client.Blazor;

// Shows the other side of a video call, or this side's own camera. The call's sound doesn't depend
// on it.
public partial class RinglyVideo : ComponentBase
{
    private ElementReference element;

    [Inject]
    private IServiceProvider Services { get; set; } = default!;

    [Parameter]
    public bool IsLocal { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? Attributes { get; set; }

    private BrowserPhone BrowserPhone =>
        (BrowserPhone)this.Services.GetService(typeof(BrowserPhone))!;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            try
            {
                await this.BrowserPhone.AttachVideoAsync(this.element, this.IsLocal);
            }
            catch (JSDisconnectedException)
            {
                // The page is gone.
            }
        }
    }
}
