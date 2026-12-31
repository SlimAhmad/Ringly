using System.ComponentModel;
using Microsoft.Extensions.Logging;
using Ringly.Client.Abstractions.Models;

namespace Ringly.Client;

public partial class RinglyPhone
{
    private void HandleEvent(CallClientEvent callEvent)
    {
        bool isCurrentCall = this.currentCall?.Id == callEvent.Handle.Id;

        switch (callEvent.EventType)
        {
            case CallClientEventTypes.CallPlaced when this.State is PhoneState.Calling:
                this.currentCall = callEvent.Handle;
                break;

            case CallClientEventTypes.CallPlaced:
                // Cancelled before the call had left.
                _ = this.TryAsync(() => this.callClient.HangupAsync(callEvent.Handle), "Cancelling");
                break;

            case CallClientEventTypes.IncomingCall when this.State is PhoneState.Ready:
                this.ReceiveCall(callEvent);
                break;

            case CallClientEventTypes.IncomingCall:
                // Busy.
                _ = this.TryAsync(() => this.callClient.HangupAsync(callEvent.Handle), "Declining");
                break;

            case CallClientEventTypes.CallAnswered when isCurrentCall:
                this.Update(() => this.StartCall(callEvent.Handle));
                break;

            case CallClientEventTypes.CallHungup when isCurrentCall:
                this.EndCall(errorMessage: null);
                break;

            case CallClientEventTypes.CallFailed when isCurrentCall:
                this.EndCall(string.IsNullOrWhiteSpace(callEvent.Reason)
                    ? $"{this.RemoteExtension} didn't answer."
                    : $"{this.RemoteExtension} didn't answer ({callEvent.Reason}).");

                break;

            case CallClientEventTypes.SoundFailed when isCurrentCall:
                this.Update(() => this.ErrorMessage = callEvent.Reason);
                break;

            case CallClientEventTypes.RegistrationLost when this.State is not PhoneState.SigningIn:
                this.Update(() => this.ErrorMessage = "The phone server can't be reached. Trying again.");
                break;

            case CallClientEventTypes.Registered when this.State is not PhoneState.SigningIn:
                this.Update(() => this.ErrorMessage = null);
                break;
        }
    }

    private void ReceiveCall(CallClientEvent callEvent)
    {
        this.Update(() =>
        {
            this.currentCall = callEvent.Handle;
            this.State = PhoneState.Ringing;
            this.RemoteExtension = callEvent.RemoteExtension;
            this.IncludesVideo = callEvent.IncludesVideo;
            this.ErrorMessage = null;
        });

        _ = this.RingAsync(ringtones => ringtones.PlayIncomingAsync());
    }

    // Reached twice for most calls: from the method that made the call and from the event.
    private void StartCall(CallHandle handle)
    {
        if (this.State is not (PhoneState.Calling or PhoneState.Ringing))
        {
            return;
        }

        this.currentCall = handle;
        this.State = PhoneState.InCall;
        this.AnsweredDate = DateTimeOffset.UtcNow;
        this.IsMuted = false;
        _ = this.RingAsync(ringtones => ringtones.StopAsync());
    }

    private void EndCall(string? errorMessage)
    {
        if (this.State is not (PhoneState.Calling or PhoneState.Ringing or PhoneState.InCall))
        {
            return;
        }

        this.Update(() =>
        {
            this.currentCall = null;
            this.State = PhoneState.Ready;
            this.RemoteExtension = null;
            this.AnsweredDate = null;
            this.IsMuted = false;
            this.IncludesVideo = false;
            this.IsVideoMuted = false;
            this.IsLoudspeakerOn = false;
            this.ErrorMessage = errorMessage;
        });

        _ = this.RingAsync(ringtones => ringtones.StopAsync());
        _ = this.TryAsync(this.phonePlatform.StopCallAudioAsync, "Releasing the sound");
    }

    private async ValueTask<bool> PrepareSoundAsync()
    {
        if (!await this.phonePlatform.RequestMicrophoneAsync())
        {
            return false;
        }

        await this.TryAsync(this.phonePlatform.StartCallAudioAsync, "Preparing the sound");

        return true;
    }

    // A ringtone that doesn't play is never a reason to lose the call.
    private async ValueTask RingAsync(Func<IRingtonePlayer, ValueTask> ring)
    {
        if (this.ringtonePlayer is IRingtonePlayer ringtones)
        {
            await this.TryAsync(() => ring(ringtones), "The ringtone");
        }
    }

    private async ValueTask TryAsync(Func<ValueTask> action, string description, Action? onSuccess = null)
    {
        try
        {
            await action();
            onSuccess?.Invoke();
        }
        catch (Exception exception)
        {
            this.logger.LogWarning(exception, "Ringly: {Description} failed.", description);
        }
    }

    // Everything on a phone's screen can change together, so one notification covers all of it. An
    // empty name means every property, in MAUI, Avalonia and WPF alike.
    private void Update(Action change)
    {
        change();

        this.phonePlatform.Dispatch(() =>
            this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty)));
    }

    private class CallEventObserver : IObserver<CallClientEvent>
    {
        private readonly Action<CallClientEvent> handleEvent;

        public CallEventObserver(Action<CallClientEvent> handleEvent) =>
            this.handleEvent = handleEvent;

        public void OnCompleted()
        {
        }

        public void OnError(Exception error)
        {
        }

        public void OnNext(CallClientEvent callEvent) =>
            this.handleEvent(callEvent);
    }
}
