using System.ComponentModel;

namespace Ringly.Client;

// A phone to put behind a screen: bind to its properties and call its methods. Methods that can
// fail for everyday reasons, such as a wrong password or no answer, return false and say why in
// ErrorMessage. They don't throw.
public interface IRinglyPhone : INotifyPropertyChanged
{
    PhoneState State { get; }

    // The extension this phone is signed in as.
    string? Extension { get; }

    // Who the current call is with.
    string? RemoteExtension { get; }

    DateTimeOffset? AnsweredDate { get; }
    bool IsMuted { get; }

    // Only some devices have a loudspeaker to switch to: hide the button on the others.
    bool HasLoudspeaker { get; }
    bool IsLoudspeakerOn { get; }
    string? ErrorMessage { get; }

    // Video needs a camera: register an IVideoSource and IVideoSink. This package brings sound only.
    bool IncludesVideo { get; }
    bool IsVideoMuted { get; }

    // For showing and hiding buttons.
    bool IsSignedOut { get; }
    bool IsReady { get; }
    bool IsCalling { get; }
    bool IsRinging { get; }
    bool IsInCall { get; }

    // Calling, ringing or in a call.
    bool HasCall { get; }

    ValueTask<bool> SignInAsync(string extension, string password);
    ValueTask SignOutAsync();

    // Completes once the other side answers, or doesn't.
    ValueTask<bool> CallAsync(string extension, bool includeVideo = false);

    ValueTask<bool> AnswerAsync();

    // Ends the call, cancels one that is still ringing, or declines an incoming one.
    ValueTask HangUpAsync();

    ValueTask SetMutedAsync(bool isMuted);
    ValueTask SetVideoMutedAsync(bool isMuted);
    ValueTask SetLoudspeakerAsync(bool isOn);
    ValueTask SendDigitsAsync(string digits);
}
