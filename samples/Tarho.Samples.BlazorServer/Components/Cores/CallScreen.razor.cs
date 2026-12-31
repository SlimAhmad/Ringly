using Microsoft.AspNetCore.Components;
using Tarho.Client;

namespace Tarho.Samples.BlazorServer.Components.Cores;

// Tarho's phone holds the state of a call and its errors, and TarhoPhoneView redraws the screen
// when they change. All that is left is what people type.
public partial class CallScreen : ComponentBase
{
    private string extension = string.Empty;
    private string password = string.Empty;
    private string targetExtension = string.Empty;

    [Inject]
    private ITarhoPhone Phone { get; set; } = default!;

    // A call that can't be made isn't an exception: the phone says why in ErrorMessage.
    private Task OnSignInClickedAsync() =>
        this.Phone.SignInAsync(this.extension, this.password).AsTask();

    private Task OnAudioCallClickedAsync() =>
        this.Phone.CallAsync(this.targetExtension).AsTask();

    private Task OnVideoCallClickedAsync() =>
        this.Phone.CallAsync(this.targetExtension, includeVideo: true).AsTask();

    private Task OnAnswerClickedAsync() =>
        this.Phone.AnswerAsync().AsTask();

    private Task OnHangupClickedAsync() =>
        this.Phone.HangUpAsync().AsTask();

    private Task OnMuteClickedAsync() =>
        this.Phone.SetMutedAsync(!this.Phone.IsMuted).AsTask();

    private Task OnVideoToggleClickedAsync() =>
        this.Phone.SetVideoMutedAsync(!this.Phone.IsVideoMuted).AsTask();

    private static string ElapsedText(ITarhoPhone phone) =>
        (DateTimeOffset.UtcNow - phone.AnsweredDate)?.ToString(@"mm\:ss") ?? string.Empty;

    private static string AvatarInitials(string? extension) =>
        string.IsNullOrEmpty(extension) ? "?" : extension[..Math.Min(2, extension.Length)];
}
