using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Logging;
using Ringly.Client.Abstractions.Models;
using SIPSorcery.Net;
using SIPSorcery.Sys;
using SIPSorceryMedia.Abstractions;

namespace Ringly.Client.SipSorcery;

public partial class SipSorceryCallClient
{
    private RTCPeerConnection CreateMediaSession(Call call, bool includeVideo = true)
    {
        var mediaSession = new RTCPeerConnection(this.BuildRtcConfiguration());
        this.AddTracks(mediaSession, includeVideo);
        this.ConnectAudioSource(mediaSession);
        this.ConnectAudioSink(mediaSession);

        if (includeVideo)
        {
            this.ConnectVideoSource(mediaSession);
            this.ConnectVideoSink(mediaSession);
        }

        // The other side's goodbye can get lost, and then only the media shows that it has gone.
        mediaSession.onconnectionstatechange += state =>
        {
            Logger.LogInformation("Ringly: media is {State}.", state);

            if (IsOver(state))
            {
                this.EndCall(call, CallClientEventTypes.CallHungup);
            }
        };

        return mediaSession;
    }

    private RTCConfiguration BuildRtcConfiguration()
    {
        IPAddress? bindAddress = this.ChooseBindAddress();

        return new RTCConfiguration
        {
            iceServers = this.options.IceServerUrls
                .Select(url => new RTCIceServer
                {
                    urls = url,
                    username = this.options.IceServerUsername,
                    credential = this.options.IceServerCredential,
                    credentialType = RTCIceCredentialType.password
                })
                .ToList(),

            X_BindAddress = bindAddress,
            X_ICEIncludeAllInterfaceAddresses = bindAddress is null
        };
    }

    // Looked up for every call, as a phone changes networks.
    private IPAddress? ChooseBindAddress()
    {
        if (!string.IsNullOrWhiteSpace(this.options.BindAddress))
        {
            return IPAddress.Parse(this.options.BindAddress);
        }

        try
        {
            string host = this.sipServer
                .Replace("sip:", string.Empty)
                .Split(';')[0]
                .Split(':')[0];

            IPAddress? serverAddress = Dns.GetHostAddresses(host, AddressFamily.InterNetwork).FirstOrDefault();

            // A server on this same machine is often in a container, which sees calls come from its
            // own network's adapter rather than from loopback.
            return serverAddress is null || IPAddress.IsLoopback(serverAddress)
                ? null
                : NetServices.GetLocalAddressForRemote(serverAddress);
        }
        catch (Exception exception)
        {
            Logger.LogInformation("Ringly: using every network adapter. {Reason}", exception.Message);

            return null;
        }
    }

    private void AddTracks(RTCPeerConnection mediaSession, bool includeVideo)
    {
        // An offer has to name at least one audio format or the server refuses the call.
        List<AudioFormat> audioFormats = this.audioSource?.GetAudioSourceFormats()
            ?? [new AudioFormat(SDPWellKnownMediaFormatsEnum.PCMU)];

        mediaSession.addTrack(new MediaStreamTrack(audioFormats, MediaStreamStatusEnum.SendRecv));

        // SIPSorcery hangs up after 30 quiet seconds. Quiet isn't over: a call on hold or with
        // silence suppression sends nothing, so a call only ends when somebody ends it.
        mediaSession.AudioStream.RtcpSession.NoActivityTimeoutMilliseconds = int.MaxValue;

        if (includeVideo && (this.videoSource is not null || this.videoSink is not null))
        {
            List<VideoFormat> videoFormats = this.videoSource?.GetVideoSourceFormats()
                ?? this.videoSink!.GetVideoSinkFormats();

            mediaSession.addTrack(new MediaStreamTrack(videoFormats, MediaStreamStatusEnum.SendRecv));
            mediaSession.VideoStream.RtcpSession.NoActivityTimeoutMilliseconds = int.MaxValue;
        }
    }

    private void ConnectAudioSource(RTCPeerConnection mediaSession)
    {
        if (this.audioSource is not IAudioSource source)
        {
            return;
        }

        EncodedSampleDelegate sendAudio = mediaSession.SendAudio;
        SourceErrorDelegate reportError = message => this.ReportSoundError("microphone", message);

        mediaSession.OnAudioFormatsNegotiated += formats => source.SetAudioSourceFormat(formats.First());

        this.FollowConnection(
            mediaSession,
            "microphone",
            startAsync: async () =>
            {
                source.OnAudioSourceEncodedSample += sendAudio;
                source.OnAudioSourceError += reportError;
                await source.StartAudio();
            },
            stopAsync: async () =>
            {
                source.OnAudioSourceEncodedSample -= sendAudio;
                source.OnAudioSourceError -= reportError;
                await source.CloseAudio();
            });
    }

    private void ConnectAudioSink(RTCPeerConnection mediaSession)
    {
        if (this.audioSink is not IAudioSink sink)
        {
            return;
        }

        SourceErrorDelegate reportError = message => this.ReportSoundError("speaker", message);

        mediaSession.OnAudioFormatsNegotiated += formats => sink.SetAudioSinkFormat(formats.First());
        mediaSession.OnAudioFrameReceived += sink.GotEncodedMediaFrame;

        this.FollowConnection(
            mediaSession,
            "speaker",
            startAsync: async () =>
            {
                sink.OnAudioSinkError += reportError;
                await sink.StartAudioSink();
            },
            stopAsync: async () =>
            {
                sink.OnAudioSinkError -= reportError;
                await sink.CloseAudioSink();
            });
    }

    private void ReportSoundError(string device, string message)
    {
        Logger.LogError("Ringly: {Device} error. {Message}", device, message);
        this.PublishEvent(CallClientEventTypes.SoundFailed, this.currentCall?.Handle, reason: message);
    }

    private void ConnectVideoSource(RTCPeerConnection mediaSession)
    {
        if (this.videoSource is not IVideoSource source)
        {
            return;
        }

        EncodedSampleDelegate sendVideo = mediaSession.SendVideo;
        SourceErrorDelegate logError = message => Logger.LogError("Ringly: camera error. {Message}", message);

        mediaSession.OnVideoFormatsNegotiated += formats => source.SetVideoSourceFormat(formats.First());

        this.FollowConnection(
            mediaSession,
            "camera",
            startAsync: async () =>
            {
                source.OnVideoSourceEncodedSample += sendVideo;
                source.OnVideoSourceError += logError;
                await source.StartVideo();
            },
            stopAsync: async () =>
            {
                source.OnVideoSourceEncodedSample -= sendVideo;
                source.OnVideoSourceError -= logError;
                await source.CloseVideo();
            });
    }

    private void ConnectVideoSink(RTCPeerConnection mediaSession)
    {
        if (this.videoSink is not IVideoSink sink)
        {
            return;
        }

        mediaSession.OnVideoFormatsNegotiated += formats => sink.SetVideoSinkFormat(formats.First());
        mediaSession.OnVideoFrameReceived += sink.GotVideoFrame;

        this.FollowConnection(
            mediaSession,
            "video",
            startAsync: sink.StartVideoSink,
            stopAsync: sink.CloseVideoSink);
    }

    // The device's microphone, speaker and camera are shared by every call, so they are started
    // once when a call connects and released once when it is over. Nothing awaits these handlers, so
    // a device that fails to open has to be logged here.
    private void FollowConnection(
        RTCPeerConnection mediaSession,
        string device,
        Func<Task> startAsync,
        Func<Task> stopAsync)
    {
        bool isStarted = false;
        bool isOver = false;
        var stateLock = new SemaphoreSlim(initialCount: 1, maxCount: 1);

        mediaSession.onconnectionstatechange += async state =>
        {
            await stateLock.WaitAsync();

            try
            {
                if (state is RTCPeerConnectionState.connected && !isStarted && !isOver)
                {
                    isStarted = true;
                    await startAsync();
                }
                else if (IsOver(state) && isStarted && !isOver)
                {
                    isOver = true;
                    await stopAsync();
                }
                else if (IsOver(state))
                {
                    isOver = true;
                }
            }
            catch (Exception exception)
            {
                Logger.LogError(
                    exception, "Ringly: the {Device} failed when media was {State}.", device, state);
            }
            finally
            {
                stateLock.Release();
            }
        };
    }

    private static bool IsOver(RTCPeerConnectionState state) =>
        state is RTCPeerConnectionState.closed
            or RTCPeerConnectionState.failed
            or RTCPeerConnectionState.disconnected;
}
