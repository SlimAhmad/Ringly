using Microsoft.AspNetCore.Components;
using Ringly.Client;
using Ringly.Samples.BlazorHybrid.ViewServices.Calls;

namespace Ringly.Samples.BlazorHybrid.Components.Cores;

public partial class CallScreen : ComponentBase, IDisposable
{
    [Inject]
    private ICallViewService ViewService { get; set; } = default!;

    private IRinglyPhone Phone => this.ViewService.Phone;

    protected override void OnInitialized() =>
        this.ViewService.StateChanged += this.OnViewServiceStateChanged;

    public void Dispose() =>
        this.ViewService.StateChanged -= this.OnViewServiceStateChanged;

    private void OnViewServiceStateChanged() =>
        this.InvokeAsync(this.StateHasChanged);

    private Task OnSignInClickedAsync() =>
        this.ViewService.SignInAsync().AsTask();

    private Task OnAudioCallClickedAsync() =>
        this.ViewService.PlaceAudioCallAsync().AsTask();

    private Task OnVideoCallClickedAsync() =>
        this.ViewService.PlaceVideoCallAsync().AsTask();

    private Task OnAnswerClickedAsync() =>
        this.ViewService.AnswerAsync().AsTask();

    private Task OnHangupClickedAsync() =>
        this.Phone.HangUpAsync().AsTask();

    private Task OnMuteClickedAsync() =>
        this.Phone.SetMutedAsync(!this.Phone.IsMuted).AsTask();

    private Task OnLoudspeakerClickedAsync() =>
        this.Phone.SetLoudspeakerAsync(!this.Phone.IsLoudspeakerOn).AsTask();

    private Task OnVideoToggleClickedAsync() =>
        this.Phone.SetVideoMutedAsync(!this.Phone.IsVideoMuted).AsTask();

    private Task OnSwitchCameraClickedAsync() =>
        this.ViewService.SwitchCameraAsync().AsTask();

    private static string AvatarInitials(string? extension) =>
        string.IsNullOrEmpty(extension) ? "?" : extension[..Math.Min(2, extension.Length)];
}
