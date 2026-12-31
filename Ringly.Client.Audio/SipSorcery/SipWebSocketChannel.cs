using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using Microsoft.Extensions.Logging;
using SIPSorcery.SIP;

namespace Ringly.Client.SipSorcery;

// SIP over one web socket to one server, for example wss://calls.example.com/ws. SIPSorcery's own
// SIPClientWebSocketChannel always connects to the server's root, while Asterisk only answers on
// /ws and a server behind a gateway can be on any path.
public class SipWebSocketChannel : SIPChannel
{
    private const string SipSubProtocol = "sip";
    private const string ServerConnectionId = "server";
    private const int ReceiveBufferSize = 8192;

    private readonly Uri serverUri;
    private readonly SemaphoreSlim sendLock;
    private readonly CancellationTokenSource disposal;
    private ClientWebSocket? webSocket;

    public SipWebSocketChannel(Uri serverUri)
    {
        this.serverUri = serverUri;
        this.sendLock = new SemaphoreSlim(initialCount: 1, maxCount: 1);
        this.disposal = new CancellationTokenSource();
        this.IsReliable = true;
        this.IsSecure = serverUri.Scheme == Uri.UriSchemeWss;
        this.SIPProtocol = this.IsSecure ? SIPProtocolsEnum.wss : SIPProtocolsEnum.ws;
        this.ListeningIPAddress = IPAddress.Any;
        this.Port = SIPConstants.GetDefaultPort(this.SIPProtocol);
    }

    // Raised when an open connection drops, so that the phone can sign in again straight away
    // instead of missing calls until its next refresh.
    public event Action? ConnectionLost;

    public override Task<SocketError> SendAsync(
        SIPEndPoint destination,
        byte[] buffer,
        bool canInitiateConnection,
        string? connectionIDHint = null) =>
            this.SendAsync(destination, buffer, canInitiateConnection);

    public override Task<SocketError> SendSecureAsync(
        SIPEndPoint destination,
        byte[] buffer,
        string serverCertificateName,
        bool canInitiateConnection,
        string? connectionIDHint = null) =>
            this.SendAsync(destination, buffer, canInitiateConnection);

    public override bool HasConnection(string connectionID) =>
        connectionID == ServerConnectionId && this.IsConnected;

    public override bool HasConnection(SIPEndPoint remoteEndPoint) => this.IsConnected;
    public override bool HasConnection(Uri serverUri) => serverUri == this.serverUri && this.IsConnected;
    public override bool IsAddressFamilySupported(AddressFamily addressFamily) => true;
    public override bool IsProtocolSupported(SIPProtocolsEnum protocol) => protocol == this.SIPProtocol;

    public override void Close()
    {
        if (this.Closed)
        {
            return;
        }

        this.Closed = true;
        this.disposal.Cancel();
        this.webSocket?.Dispose();
    }

    public override void Dispose() => this.Close();

    private bool IsConnected => this.webSocket?.State == WebSocketState.Open;

    private async Task<SocketError> SendAsync(
        SIPEndPoint destination,
        byte[] buffer,
        bool canInitiateConnection)
    {
        try
        {
            await this.sendLock.WaitAsync(this.disposal.Token);

            try
            {
                if (!this.IsConnected)
                {
                    if (!canInitiateConnection)
                    {
                        return SocketError.NotConnected;
                    }

                    await this.ConnectAsync(destination);
                }

                await this.webSocket!.SendAsync(
                    buffer,
                    WebSocketMessageType.Text,
                    endOfMessage: true,
                    this.disposal.Token);

                return SocketError.Success;
            }
            finally
            {
                this.sendLock.Release();
            }
        }
        catch (OperationCanceledException)
        {
            return SocketError.Shutdown;
        }
        catch (Exception exception)
        {
            this.logger.LogWarning(
                "Ringly: no connection to the phone server at {ServerUri}. {Reason}",
                this.serverUri,
                exception.InnerException?.Message ?? exception.Message);

            return SocketError.ConnectionRefused;
        }
    }

    private async Task ConnectAsync(SIPEndPoint destination)
    {
        this.webSocket?.Dispose();
        var newWebSocket = new ClientWebSocket();
        newWebSocket.Options.AddSubProtocol(SipSubProtocol);
        await newWebSocket.ConnectAsync(this.serverUri, this.disposal.Token);
        this.webSocket = newWebSocket;

        _ = this.ReceiveAsync(newWebSocket, destination);
    }

    private async Task ReceiveAsync(ClientWebSocket openWebSocket, SIPEndPoint server)
    {
        var localEndPoint = new SIPEndPoint(this.SIPProtocol, IPAddress.Any, 0, this.ID, ServerConnectionId);

        var remoteEndPoint = new SIPEndPoint(
            this.SIPProtocol, server.Address, server.Port, this.ID, ServerConnectionId);

        var buffer = new byte[ReceiveBufferSize];

        try
        {
            while (openWebSocket.State == WebSocketState.Open)
            {
                using var message = new MemoryStream();
                WebSocketReceiveResult received;

                do
                {
                    received = await openWebSocket.ReceiveAsync(buffer, this.disposal.Token);
                    message.Write(buffer, 0, received.Count);
                }
                while (!received.EndOfMessage);

                if (message.Length > 0 && this.SIPMessageReceived is not null)
                {
                    await this.SIPMessageReceived(this, localEndPoint, remoteEndPoint, message.ToArray());
                }
            }
        }
        catch (Exception exception) when (!this.Closed)
        {
            this.logger.LogWarning(
                "Ringly: the connection to the phone server dropped. {Reason}", exception.Message);
        }
        catch (Exception)
        {
            return;
        }

        if (!this.Closed)
        {
            this.ConnectionLost?.Invoke();
        }
    }
}
