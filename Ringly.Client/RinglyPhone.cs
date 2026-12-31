using System.ComponentModel;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Ringly.Client.Abstractions;
using Ringly.Client.Abstractions.Models;

namespace Ringly.Client;

public partial class RinglyPhone : IRinglyPhone, IDisposable
{
    private readonly ICallClient callClient;
    private readonly IPhonePlatform phonePlatform;
    private readonly IRingtonePlayer? ringtonePlayer;
    private readonly ILogger<RinglyPhone> logger;
    private readonly IDisposable eventSubscription;
    private CallHandle? currentCall;
    private int callAttempts;

    public RinglyPhone(
        ICallClient callClient,
        IPhonePlatform? phonePlatform = null,
        IRingtonePlayer? ringtonePlayer = null,
        ILogger<RinglyPhone>? logger = null)
    {
        this.callClient = callClient;
        this.phonePlatform = phonePlatform ?? new DefaultPhonePlatform();
        this.ringtonePlayer = ringtonePlayer;
        this.logger = logger ?? NullLogger<RinglyPhone>.Instance;

        this.eventSubscription = callClient.StreamEvents().Subscribe(
            new CallEventObserver(callEvent => this.phonePlatform.Dispatch(() => this.HandleEvent(callEvent))));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public PhoneState State { get; private set; } = PhoneState.SignedOut;
    public string? Extension { get; private set; }
    public string? RemoteExtension { get; private set; }
    public DateTimeOffset? AnsweredDate { get; private set; }
    public bool IsMuted { get; private set; }
    public bool HasLoudspeaker => this.phonePlatform.HasLoudspeaker;
    public bool IsLoudspeakerOn { get; private set; }
    public string? ErrorMessage { get; private set; }
    public bool IncludesVideo { get; private set; }
    public bool IsVideoMuted { get; private set; }

    public bool IsSignedOut => this.State is PhoneState.SignedOut or PhoneState.SigningIn;
    public bool IsReady => this.State is PhoneState.Ready;
    public bool IsCalling => this.State is PhoneState.Calling;
    public bool IsRinging => this.State is PhoneState.Ringing;
    public bool IsInCall => this.State is PhoneState.InCall;
    public bool HasCall => this.IsCalling || this.IsRinging || this.IsInCall;

    public async ValueTask<bool> SignInAsync(string extension, string password)
    {
        if (this.State is not (PhoneState.SignedOut or PhoneState.Ready))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(extension) || string.IsNullOrEmpty(password))
        {
            this.Update(() => this.ErrorMessage = "Enter an extension and a password.");

            return false;
        }

        this.Update(() =>
        {
            this.State = PhoneState.SigningIn;
            this.ErrorMessage = null;
        });

        try
        {
            await this.callClient.RegisterAsync(
                new SipCredentials { Extension = extension.Trim(), Password = password });

            this.Update(() =>
            {
                this.Extension = extension.Trim();
                this.State = this.State is PhoneState.SigningIn ? PhoneState.Ready : this.State;
            });

            return true;
        }
        catch (Exception exception)
        {
            this.logger.LogWarning(exception, "Ringly: signing in as {Extension} failed.", extension);

            this.Update(() =>
            {
                this.State = PhoneState.SignedOut;
                this.ErrorMessage = $"Couldn't sign in. {exception.Message}";
            });

            return false;
        }
    }

    public async ValueTask SignOutAsync()
    {
        await this.HangUpAsync();
        await this.TryAsync(this.callClient.UnregisterAsync, "Signing out");

        this.Update(() =>
        {
            this.State = PhoneState.SignedOut;
            this.Extension = null;
            this.ErrorMessage = null;
        });
    }

    public async ValueTask<bool> CallAsync(string extension, bool includeVideo = false)
    {
        if (this.State is not PhoneState.Ready)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(extension))
        {
            this.Update(() => this.ErrorMessage = "Enter an extension to call.");

            return false;
        }

        int callAttempt = ++this.callAttempts;

        this.Update(() =>
        {
            this.State = PhoneState.Calling;
            this.RemoteExtension = extension.Trim();
            this.IncludesVideo = includeVideo;
            this.ErrorMessage = null;
        });

        if (!await this.PrepareSoundAsync())
        {
            this.EndCall("Calls need the microphone. Allow it in the settings of this device or browser.");

            return false;
        }

        // The person may have cancelled while being asked for the microphone.
        if (!this.IsCalling || callAttempt != this.callAttempts)
        {
            return false;
        }

        await this.RingAsync(ringtones => ringtones.PlayOutgoingAsync());

        try
        {
            CallHandle handle = await this.callClient.PlaceCallAsync(extension.Trim(), includeVideo);

            if (callAttempt == this.callAttempts)
            {
                this.Update(() => this.StartCall(handle));
            }

            return this.IsInCall;
        }
        catch (Exception exception)
        {
            this.logger.LogInformation(exception, "Ringly: the call to {Extension} didn't connect.", extension);

            // Cancelled, or already ended by an event that gave a better reason.
            if (this.IsCalling && callAttempt == this.callAttempts)
            {
                this.EndCall($"{extension.Trim()} didn't answer.");
            }

            return false;
        }
    }

    public async ValueTask<bool> AnswerAsync()
    {
        if (this.State is not PhoneState.Ringing || this.currentCall is not CallHandle incomingCall)
        {
            return false;
        }

        await this.RingAsync(ringtones => ringtones.StopAsync());

        if (!await this.PrepareSoundAsync())
        {
            await this.HangUpAsync();

            this.Update(() =>
                this.ErrorMessage = "Calls need the microphone. Allow it in the settings of this device or browser.");

            return false;
        }

        // The caller may have given up in the meantime.
        if (this.currentCall?.Id != incomingCall.Id)
        {
            return false;
        }

        try
        {
            await this.callClient.AnswerCallAsync(incomingCall);
            this.Update(() => this.StartCall(incomingCall));

            return this.IsInCall;
        }
        catch (Exception exception)
        {
            this.logger.LogWarning(exception, "Ringly: answering the call failed.");
            this.EndCall($"Couldn't answer the call. {exception.Message}");

            return false;
        }
    }

    public async ValueTask HangUpAsync()
    {
        CallHandle? call = this.currentCall;
        this.EndCall(errorMessage: null);

        if (call is not null)
        {
            await this.TryAsync(() => this.callClient.HangupAsync(call), "Hanging up");
        }
    }

    public async ValueTask SetMutedAsync(bool isMuted)
    {
        if (!this.IsInCall)
        {
            return;
        }

        await this.TryAsync(
            () => isMuted ? this.callClient.MuteAsync() : this.callClient.UnmuteAsync(),
            "Muting",
            onSuccess: () => this.Update(() => this.IsMuted = isMuted));
    }

    public async ValueTask SetVideoMutedAsync(bool isMuted)
    {
        if (!this.IsInCall || !this.IncludesVideo)
        {
            return;
        }

        await this.TryAsync(
            () => isMuted ? this.callClient.MuteVideoAsync() : this.callClient.UnmuteVideoAsync(),
            "Muting the video",
            onSuccess: () => this.Update(() => this.IsVideoMuted = isMuted));
    }

    public async ValueTask SetLoudspeakerAsync(bool isOn)
    {
        if (!this.HasLoudspeaker || !(this.IsCalling || this.IsInCall))
        {
            return;
        }

        await this.TryAsync(
            () => this.phonePlatform.SetLoudspeakerAsync(isOn),
            "Switching the loudspeaker",
            onSuccess: () => this.Update(() => this.IsLoudspeakerOn = isOn));
    }

    public async ValueTask SendDigitsAsync(string digits)
    {
        if (this.IsInCall && this.currentCall is CallHandle call)
        {
            await this.TryAsync(() => this.callClient.SendDigitsAsync(call, digits), "Sending keys");
        }
    }

    public void Dispose() =>
        this.eventSubscription.Dispose();
}
