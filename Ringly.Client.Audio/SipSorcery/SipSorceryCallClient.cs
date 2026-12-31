using System.Net;
using System.Reactive.Subjects;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ringly.Client.Abstractions;
using Ringly.Client.Abstractions.Models;
using SIPSorcery.Net;
using SIPSorcery.SIP;
using SIPSorcery.SIP.App;
using SIPSorceryMedia.Abstractions;

namespace Ringly.Client.SipSorcery;

// One phone, with one call at a time.
public partial class SipSorceryCallClient : ICallClient, IDisposable
{
    // Wi-Fi jitter alone trips SIPSorcery's defaults of 8 and 16 seconds, ending healthy calls.
    private const int IceDisconnectedSeconds = 90;
    private const int IceFailedSeconds = 120;

    // Fetched each time: a stored one could keep SIPSorcery's silent default logger for good, if
    // this class is created before the app sets SIPSorcery.LogFactory.
    private static ILogger Logger => SIPSorcery.LogFactory.CreateLogger<SipSorceryCallClient>();

    private readonly SipSorceryCallOptions options;
    private readonly SIPTransport sipTransport;
    private readonly SIPUserAgent userAgent;
    private readonly Subject<CallClientEvent> events;
    private readonly string sipServer;
    private readonly IAudioSource? audioSource;
    private readonly IAudioSink? audioSink;
    private readonly IVideoSource? videoSource;
    private readonly IVideoSink? videoSink;
    private readonly Lock callLock;
    private Call? currentCall;
    private SipCredentials? registeredCredentials;
    private SIPRegistrationUserAgent? registrationAgent;

    // Without an audio source and sink calls still connect, in silence. Ringly.Client.Audio brings
    // both for the device's microphone and speaker.
    public SipSorceryCallClient(
        IOptions<SipSorceryCallOptions> options,
        IAudioSource? audioSource = null,
        IAudioSink? audioSink = null,
        IVideoSource? videoSource = null,
        IVideoSink? videoSink = null)
    {
        this.options = options.Value;
        this.audioSource = audioSource;
        this.audioSink = audioSink;
        this.videoSource = videoSource;
        this.videoSink = videoSink;
        this.callLock = new Lock();
        this.events = new Subject<CallClientEvent>();

        RtpIceChannel.DISCONNECTED_TIMEOUT_PERIOD = IceDisconnectedSeconds;
        RtpIceChannel.FAILED_TIMEOUT_PERIOD = IceFailedSeconds;

        this.sipTransport = new SIPTransport();
        this.sipServer = this.AddServerChannel(this.options.RegistrarHost);
        this.SendEverythingToServer();

        // Exclusive, as nothing else uses this transport: otherwise SIPSorcery leaves requests it
        // doesn't handle, such as the server's own checks, without any answer.
        this.userAgent = new SIPUserAgent(this.sipTransport, null, isTransportExclusive: true);
        this.sipTransport.SIPTransportRequestReceived += this.HandleRequestDuringCallAsync;
        this.userAgent.OnIncomingCall += this.HandleIncomingCall;
        this.userAgent.OnDtmfTone += this.HandleDtmfTone;
        this.userAgent.OnCallHungup += this.HandleCallHungup;
        this.userAgent.ServerCallCancelled += this.HandleServerCallCancelled;
        this.userAgent.ServerCallRingTimeout += this.HandleServerCallRingTimeout;
        this.userAgent.ClientCallAnswered += this.HandleClientCallAnswered;
        this.userAgent.ClientCallFailed += this.HandleClientCallFailed;
    }

    public async ValueTask RegisterAsync(SipCredentials credentials)
    {
        // Two agents refreshing one extension make the server refuse both.
        this.StopRegistration(isSigningOut: false);

        var registration =
            new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var newRegistrationAgent = new SIPRegistrationUserAgent(
            this.sipTransport,
            credentials.Extension,
            credentials.Password,
            this.sipServer,
            this.options.RegistrationExpirySeconds,
            maxRegistrationAttemptTimeout: this.options.RegistrationTimeoutSeconds,
            registerFailureRetryInterval: 5);

        newRegistrationAgent.RegistrationSuccessful += (uri, response) =>
        {
            this.registeredCredentials = credentials;
            registration.TrySetResult();
            this.PublishEvent(CallClientEventTypes.Registered);
        };

        newRegistrationAgent.RegistrationFailed += (uri, response, errorMessage) =>
            this.HandleRegistrationFailure(registration, DescribeRegistrationFailure(response, errorMessage));

        newRegistrationAgent.RegistrationTemporaryFailure += (uri, response, errorMessage) =>
            this.HandleRegistrationFailure(registration, DescribeRegistrationFailure(response, errorMessage));

        this.registrationAgent = newRegistrationAgent;
        newRegistrationAgent.Start();

        try
        {
            // The agent reports every other failure itself.
            await registration.Task.WaitAsync(
                TimeSpan.FromSeconds(this.options.RegistrationTimeoutSeconds));
        }
        catch (TimeoutException)
        {
            this.StopRegistration(isSigningOut: false);

            throw new InvalidOperationException("The phone server didn't answer.");
        }
        catch
        {
            this.StopRegistration(isSigningOut: false);

            throw;
        }
    }

    public ValueTask UnregisterAsync()
    {
        this.StopRegistration(isSigningOut: true);
        this.registeredCredentials = null;

        return ValueTask.CompletedTask;
    }

    public async ValueTask<CallHandle> PlaceCallAsync(string targetExtension, bool includeVideo = true)
    {
        var call = new Call();

        lock (this.callLock)
        {
            if (this.currentCall is not null)
            {
                throw new InvalidOperationException("There is already a call.");
            }

            this.currentCall = call;
        }

        this.PublishEvent(CallClientEventTypes.CallPlaced, call.Handle, targetExtension, includeVideo);

        try
        {
            call.MediaSession = this.CreateMediaSession(call, includeVideo);

            bool isAnswered = !call.IsEnded && await this.userAgent.Call(
                this.BuildDestination(targetExtension),
                username: this.registeredCredentials?.Extension,
                password: this.registeredCredentials?.Password,
                call.MediaSession);

            if (!isAnswered || call.IsEnded)
            {
                throw new InvalidOperationException($"{targetExtension} didn't answer.");
            }

            return call.Handle;
        }
        catch
        {
            this.EndCall(call, CallClientEventTypes.CallFailed);

            throw;
        }
    }

    public async ValueTask AnswerCallAsync(CallHandle handle)
    {
        Call call = this.FindCall(handle);

        if (call.IncomingCall is not SIPServerUserAgent incomingCall)
        {
            throw new InvalidOperationException($"Call '{handle.Id}' isn't waiting for an answer.");
        }

        call.IncomingCall = null;
        call.IsIncoming = true;

        try
        {
            call.MediaSession = this.CreateMediaSession(call, call.OffersVideo);

            if (!await this.userAgent.Answer(incomingCall, call.MediaSession))
            {
                throw new InvalidOperationException("The call ended before it was answered.");
            }
        }
        catch
        {
            this.EndCall(call, CallClientEventTypes.CallFailed);

            throw;
        }

        this.PublishEvent(CallClientEventTypes.CallAnswered, call.Handle);
    }

    public async ValueTask HangupAsync(CallHandle handle)
    {
        Call? call;

        lock (this.callLock)
        {
            call = this.currentCall?.Handle.Id == handle.Id ? this.currentCall : null;
        }

        if (call is null)
        {
            return;
        }

        try
        {
            if (call.IncomingCall is SIPServerUserAgent incomingCall)
            {
                incomingCall.Reject(SIPResponseStatusCodesEnum.BusyHere, "Declined");
            }
            else if (call.IsIncoming)
            {
                await this.HangUpAnsweredCallAsync();
            }
            else if (this.userAgent.IsCallActive)
            {
                this.userAgent.Hangup();
            }
            else
            {
                this.userAgent.Cancel();
            }
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "Ringly: hanging up call {CallHandleId} failed.", handle.Id);
        }

        this.EndCall(call, CallClientEventTypes.CallHungup);
    }

    public async ValueTask SendDigitsAsync(CallHandle handle, string digits)
    {
        this.FindCall(handle);

        foreach (char digit in digits)
        {
            int tone = "0123456789*#".IndexOf(digit);

            if (tone < 0)
            {
                throw new ArgumentException($"'{digit}' isn't a key on a phone.", nameof(digits));
            }

            await this.userAgent.SendDtmf((byte)tone);
        }
    }

    public async ValueTask MuteAsync()
    {
        if (this.audioSource is not null)
        {
            await this.audioSource.PauseAudio();
        }
    }

    public async ValueTask UnmuteAsync()
    {
        if (this.audioSource is not null)
        {
            await this.audioSource.ResumeAudio();
        }
    }

    public async ValueTask MuteVideoAsync()
    {
        if (this.videoSource is not null)
        {
            await this.videoSource.PauseVideo();
        }
    }

    public async ValueTask UnmuteVideoAsync()
    {
        if (this.videoSource is not null)
        {
            await this.videoSource.ResumeVideo();
        }
    }

    public IObservable<CallClientEvent> StreamEvents() => this.events;

    public void Dispose()
    {
        this.StopRegistration(isSigningOut: false);
        this.sipTransport.SIPTransportRequestReceived -= this.HandleRequestDuringCallAsync;
        this.userAgent.OnIncomingCall -= this.HandleIncomingCall;
        this.userAgent.OnDtmfTone -= this.HandleDtmfTone;
        this.userAgent.OnCallHungup -= this.HandleCallHungup;
        this.userAgent.ServerCallCancelled -= this.HandleServerCallCancelled;
        this.userAgent.ServerCallRingTimeout -= this.HandleServerCallRingTimeout;
        this.userAgent.ClientCallAnswered -= this.HandleClientCallAnswered;
        this.userAgent.ClientCallFailed -= this.HandleClientCallFailed;

        this.currentCall?.MediaSession?.Close("disposed");
        this.currentCall = null;
        this.userAgent.Close();
        this.sipTransport.Shutdown();
        this.events.OnCompleted();
    }

    // Returns the server the way SIPSorcery names it, such as "sip:calls.example.com:443;transport=wss".
    private string AddServerChannel(string server)
    {
        if (server.StartsWith("ws://", StringComparison.OrdinalIgnoreCase)
            || server.StartsWith("wss://", StringComparison.OrdinalIgnoreCase))
        {
            var serverUri = new Uri(server);
            var webSocketChannel = new SipWebSocketChannel(serverUri);
            webSocketChannel.ConnectionLost += this.HandleConnectionLost;
            this.sipTransport.AddSIPChannel(webSocketChannel);

            return $"sip:{serverUri.Host}:{serverUri.Port};transport={serverUri.Scheme}";
        }

        this.sipTransport.AddSIPChannel(new SIPUDPChannel(IPAddress.Any, 0));

        return server;
    }

    // A server behind a router or in a container names itself by an address that only works on its own
    // network. Following it, as SIPSorcery does, would lose messages such as hanging up.
    private void SendEverythingToServer()
    {
        SIPURI serverUri = SIPURI.ParseSIPURIRelaxed(this.sipServer);

        this.sipTransport.ResolveSIPUriCallbackAsync = (uri, preferIPv6, cancellationToken) =>
            SIPDns.ResolveAsync(AddressServer(uri), preferIPv6, cancellationToken);

        this.sipTransport.ResolveSIPUriFromCacheCallback = (uri, preferIPv6) =>
            SIPDns.ResolveFromCache(AddressServer(uri), preferIPv6);

        SIPURI AddressServer(SIPURI uri)
        {
            SIPURI address = serverUri.CopyOf();

            // SIPSorcery tries messages too large for UDP over TCP first.
            if (uri.Protocol is SIPProtocolsEnum.tcp)
            {
                address.Protocol = SIPProtocolsEnum.tcp;
            }

            return address;
        }
    }

    // An extension alone isn't an address: SIPSorcery would read "1001" as the IP 0.0.3.233.
    private string BuildDestination(string targetExtension)
    {
        string server = this.sipServer.StartsWith("sip:") ? this.sipServer["sip:".Length..] : this.sipServer;

        return $"sip:{targetExtension}@{server}";
    }

    private Call FindCall(CallHandle handle)
    {
        lock (this.callLock)
        {
            return this.currentCall?.Handle.Id == handle.Id
                ? this.currentCall
                : throw new InvalidOperationException($"There is no call '{handle.Id}'.");
        }
    }

    // An answered call can't be hung up until the server has confirmed the answer, moments later.
    private async ValueTask HangUpAnsweredCallAsync()
    {
        for (int attempt = 0; attempt < 40 && !this.userAgent.IsCallActive; attempt++)
        {
            await Task.Delay(millisecondsDelay: 50);
        }

        this.userAgent.Hangup();
    }

    private void StopRegistration(bool isSigningOut)
    {
        this.registrationAgent?.Stop(sendZeroExpiryRegister: isSigningOut);
        this.registrationAgent = null;
    }

    private class Call
    {
        public CallHandle Handle { get; } = new() { Id = Guid.NewGuid().ToString() };
        public SIPServerUserAgent? IncomingCall { get; set; }
        public RTCPeerConnection? MediaSession { get; set; }
        public bool IsIncoming { get; set; }
        public bool OffersVideo { get; set; }
        public bool IsEnded { get; set; }
    }
}
