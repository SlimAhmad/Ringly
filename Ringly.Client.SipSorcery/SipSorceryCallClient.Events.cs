using Microsoft.Extensions.Logging;
using Ringly.Client.Abstractions.Models;
using SIPSorcery.Net;
using SIPSorcery.SIP;
using SIPSorcery.SIP.App;

namespace Ringly.Client.SipSorcery;

public partial class SipSorceryCallClient
{
    private void HandleIncomingCall(SIPUserAgent incomingUserAgent, SIPRequest sipRequest)
    {
        SIPServerUserAgent incomingCall = incomingUserAgent.AcceptCall(sipRequest);
        var call = new Call { IncomingCall = incomingCall };
        bool isBusy;

        lock (this.callLock)
        {
            isBusy = this.currentCall is not null;
            this.currentCall ??= call;
        }

        if (isBusy)
        {
            incomingCall.Reject(SIPResponseStatusCodesEnum.BusyHere, "Busy");

            return;
        }

        call.OffersVideo = OffersVideo(sipRequest);

        this.PublishEvent(
            CallClientEventTypes.IncomingCall,
            call.Handle,
            sipRequest.Header.From.FromURI.User,
            call.OffersVideo);
    }

    // During a call SIPSorcery ignores everything that isn't part of it. Another caller would then
    // hear ringing until they give up, and the server, checking whether the phone is still there,
    // would conclude that it isn't.
    private async Task HandleRequestDuringCallAsync(
        SIPEndPoint localEndPoint, SIPEndPoint remoteEndPoint, SIPRequest sipRequest)
    {
        bool isPartOfACall = !string.IsNullOrEmpty(sipRequest.Header.To?.ToTag);

        if (this.userAgent.Dialogue is null || isPartOfACall)
        {
            return;
        }

        if (sipRequest.Method is SIPMethodsEnum.OPTIONS)
        {
            await this.sipTransport.SendResponseAsync(
                SIPResponse.GetResponse(sipRequest, SIPResponseStatusCodesEnum.Ok, null));
        }
        else if (sipRequest.Method is SIPMethodsEnum.INVITE && string.IsNullOrEmpty(sipRequest.Header.Replaces))
        {
            var transaction = new UASInviteTransaction(this.sipTransport, sipRequest, null);

            transaction.SendFinalResponse(
                SIPResponse.GetResponse(sipRequest, SIPResponseStatusCodesEnum.BusyHere, null));
        }
    }

    private static bool OffersVideo(SIPRequest sipRequest)
    {
        try
        {
            return SDP.ParseSDPDescription(sipRequest.Body).Media
                .Any(media => media.Media == SDPMediaTypesEnum.video);
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "Ringly: the incoming call's media description can't be read.");

            return false;
        }
    }

    private void HandleDtmfTone(byte tone, int duration) =>
        this.PublishEvent(
            $"{CallClientEventTypes.DtmfPrefix}{tone}",
            this.currentCall?.Handle);

    private void HandleCallHungup(SIPDialogue dialogue) =>
        this.EndCurrentCall(CallClientEventTypes.CallHungup);

    // The caller gave up before it was answered.
    private void HandleServerCallCancelled(ISIPServerUserAgent incomingCall, SIPRequest cancelRequest) =>
        this.EndIncomingCall(incomingCall);

    private void HandleServerCallRingTimeout(ISIPServerUserAgent incomingCall) =>
        this.EndIncomingCall(incomingCall);

    private void EndIncomingCall(ISIPServerUserAgent incomingCall)
    {
        if (this.currentCall is Call call && ReferenceEquals(call.IncomingCall, incomingCall))
        {
            this.EndCall(call, CallClientEventTypes.CallHungup);
        }
    }

    private void HandleClientCallAnswered(ISIPClientUserAgent clientUserAgent, SIPResponse sipResponse) =>
        this.PublishEvent(CallClientEventTypes.CallAnswered, this.currentCall?.Handle);

    private void HandleClientCallFailed(
        ISIPClientUserAgent clientUserAgent,
        string errorMessage,
        SIPResponse? sipResponse) =>
            this.EndCurrentCall(CallClientEventTypes.CallFailed, sipResponse?.ReasonPhrase ?? string.Empty);

    private void HandleRegistrationFailure(TaskCompletionSource registration, string reason)
    {
        if (!registration.TrySetException(new InvalidOperationException(reason)))
        {
            this.PublishEvent(CallClientEventTypes.RegistrationLost, reason: reason);
        }
    }

    private static string DescribeRegistrationFailure(SIPResponse? response, string errorMessage) =>
        response?.Status switch
        {
            SIPResponseStatusCodesEnum.Unauthorised
                or SIPResponseStatusCodesEnum.Forbidden
                or SIPResponseStatusCodesEnum.NotFound
                or SIPResponseStatusCodesEnum.ProxyAuthenticationRequired =>
                    "The extension or password is wrong.",

            null => "The phone server didn't answer.",
            _ => errorMessage
        };

    private void HandleConnectionLost()
    {
        if (this.registeredCredentials is null)
        {
            return;
        }

        this.PublishEvent(
            CallClientEventTypes.RegistrationLost,
            reason: "The connection to the phone server dropped.");

        _ = this.RegisterAgainAsync();
    }

    private async Task RegisterAgainAsync()
    {
        while (this.registrationAgent is SIPRegistrationUserAgent agent && this.registeredCredentials is not null)
        {
            await Task.Delay(TimeSpan.FromSeconds(2));

            if (!ReferenceEquals(agent, this.registrationAgent))
            {
                return;
            }

            try
            {
                await this.RegisterAsync(this.registeredCredentials);

                return;
            }
            catch (Exception exception)
            {
                Logger.LogWarning("Ringly: signing in again failed. {Reason}", exception.Message);

                // RegisterAsync stops the agent when it fails, and stopping also means signed out.
                this.registrationAgent ??= agent;
            }
        }
    }

    private void EndCurrentCall(string eventType, string reason = "")
    {
        if (this.currentCall is Call call)
        {
            this.EndCall(call, eventType, reason);
        }
    }

    // A call can be seen to end in several places at once: the hang up itself, the server's message
    // and the media closing. Only the first one is reported.
    private void EndCall(Call call, string eventType, string reason = "")
    {
        lock (this.callLock)
        {
            if (call.IsEnded)
            {
                return;
            }

            call.IsEnded = true;
            this.currentCall = ReferenceEquals(this.currentCall, call) ? null : this.currentCall;
        }

        if (call.MediaSession is RTCPeerConnection { IsClosed: false } mediaSession)
        {
            mediaSession.Close("call ended");
        }

        this.PublishEvent(eventType, call.Handle, reason: reason);
    }

    private void PublishEvent(
        string eventType,
        CallHandle? handle = null,
        string remoteExtension = "",
        bool includesVideo = false,
        string reason = "") =>
            this.events.OnNext(new CallClientEvent
            {
                EventType = eventType,
                Handle = handle ?? new CallHandle(),
                OccurredDate = DateTimeOffset.UtcNow,
                RemoteExtension = remoteExtension,
                IncludesVideo = includesVideo,
                Reason = reason
            });
}
