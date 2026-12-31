using System.Reactive.Linq;
using System.Reactive.Subjects;
using Ringly.Client.Abstractions;
using Ringly.Client.Abstractions.Models;

namespace Ringly.Client.Blazor;

// Calls made by the browser itself, over WebRTC, so the sound never passes through .NET.
internal class BrowserCallClient : ICallClient, IDisposable
{
    private readonly BrowserPhone browserPhone;
    private readonly Subject<CallClientEvent> events;
    private OutgoingCall? outgoingCall;

    public BrowserCallClient(BrowserPhone browserPhone)
    {
        this.browserPhone = browserPhone;
        this.events = new Subject<CallClientEvent>();
        this.browserPhone.EventReceived += this.HandleEvent;
    }

    public async ValueTask RegisterAsync(SipCredentials credentials)
    {
        string? error = await this.browserPhone.InvokeAsync<string?>(
            "signIn", credentials.Extension, credentials.Password);

        if (error is not null)
        {
            throw new InvalidOperationException(error);
        }
    }

    public ValueTask UnregisterAsync() =>
        this.browserPhone.InvokeAsync("signOut");

    // The browser returns the call's id at once. An event tells when the other side answers.
    public async ValueTask<CallHandle> PlaceCallAsync(string targetExtension, bool includeVideo = true)
    {
        var newCall = new OutgoingCall();
        this.outgoingCall = newCall;
        newCall.Id = await this.browserPhone.InvokeAsync<string>("call", targetExtension, includeVideo);

        return await newCall.Answered.Task;
    }

    public ValueTask AnswerCallAsync(CallHandle handle) =>
        this.browserPhone.InvokeAsync("answer", handle.Id);

    public ValueTask HangupAsync(CallHandle handle) =>
        this.browserPhone.InvokeAsync("hangUp", handle.Id);

    public ValueTask SendDigitsAsync(CallHandle handle, string digits) =>
        this.browserPhone.InvokeAsync("sendDigits", handle.Id, digits);

    public ValueTask MuteAsync() =>
        this.browserPhone.InvokeAsync("setTrackEnabled", "audio", false);

    public ValueTask UnmuteAsync() =>
        this.browserPhone.InvokeAsync("setTrackEnabled", "audio", true);

    public ValueTask MuteVideoAsync() =>
        this.browserPhone.InvokeAsync("setTrackEnabled", "video", false);

    public ValueTask UnmuteVideoAsync() =>
        this.browserPhone.InvokeAsync("setTrackEnabled", "video", true);

    public IObservable<CallClientEvent> StreamEvents() =>
        this.events.AsObservable();

    public void Dispose()
    {
        this.browserPhone.EventReceived -= this.HandleEvent;
        this.outgoingCall?.Answered.TrySetCanceled();
        this.events.Dispose();
    }

    private void HandleEvent(BrowserPhoneEvent phoneEvent)
    {
        var handle = new CallHandle { Id = phoneEvent.CallId };

        // The browser tells of the call before it returns the call's id.
        if (phoneEvent.EventType is CallClientEventTypes.CallPlaced && this.outgoingCall is not null)
        {
            this.outgoingCall.Id = phoneEvent.CallId;
        }

        this.events.OnNext(new CallClientEvent
        {
            EventType = phoneEvent.EventType,
            Handle = handle,
            OccurredDate = DateTimeOffset.UtcNow,
            RemoteExtension = phoneEvent.RemoteExtension,
            IncludesVideo = phoneEvent.IncludesVideo,
            Reason = phoneEvent.Reason
        });

        if (this.outgoingCall?.Id == phoneEvent.CallId)
        {
            this.CompleteOutgoingCall(this.outgoingCall, phoneEvent, handle);
        }
    }

    private void CompleteOutgoingCall(OutgoingCall call, BrowserPhoneEvent phoneEvent, CallHandle handle)
    {
        switch (phoneEvent.EventType)
        {
            case CallClientEventTypes.CallAnswered:
                call.Answered.TrySetResult(handle);
                break;

            case CallClientEventTypes.CallHungup or CallClientEventTypes.CallFailed:
                call.Answered.TrySetException(
                    new InvalidOperationException($"The call wasn't answered. {phoneEvent.Reason}"));

                this.outgoingCall = null;
                break;
        }
    }

    private class OutgoingCall
    {
        public string? Id { get; set; }

        public TaskCompletionSource<CallHandle> Answered { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
