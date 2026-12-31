using Ringly.Client;

namespace Ringly.Samples.BlazorHybrid.ViewServices.Calls;

// The one dependency of CallScreen. Ringly's phone already holds the state of a call and its errors,
// so all this adds is what the screen types, the timer and the video pictures.
public interface ICallViewService : IDisposable
{
    // Something changed that the screen didn't do itself.
    event Action? StateChanged;

    IRinglyPhone Phone { get; }
    string Extension { get; set; }
    string Password { get; set; }
    string TargetExtension { get; set; }
    string ElapsedText { get; }
    string? RemoteVideoDataUri { get; }
    string? LocalVideoDataUri { get; }

    ValueTask SignInAsync();
    ValueTask PlaceAudioCallAsync();
    ValueTask PlaceVideoCallAsync();
    ValueTask AnswerAsync();
    ValueTask SwitchCameraAsync();
}
