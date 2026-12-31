using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Reactive.Subjects;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using RESTFulSense.Clients;

namespace Ringly.Asterisk.Brokers;

public partial class AsteriskBroker : IAsteriskBroker, IDisposable
{
    private static readonly TimeSpan InitialReconnectDelay = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan MaxReconnectDelay = TimeSpan.FromSeconds(30);

    private readonly HttpClient httpClient;
    private readonly IRESTFulApiFactoryClient apiClient;
    private readonly Subject<JsonElement> ariEvents;
    private readonly Subject<IReadOnlyDictionary<string, string>> amiEvents;
    private readonly AsteriskOptions asteriskOptions;
    private readonly ILogger<AsteriskBroker> logger;
    private readonly CancellationTokenSource disposal;

    public AsteriskBroker(IOptions<AsteriskOptions> options, ILogger<AsteriskBroker>? logger = null)
    {
        this.logger = logger ?? NullLogger<AsteriskBroker>.Instance;
        this.disposal = new CancellationTokenSource();
        AsteriskOptions asteriskOptions = options.Value;
        this.asteriskOptions = asteriskOptions;

        // REST calls target the ARI HTTP API under /ari/ — asteriskOptions.BaseUrl itself stays
        // the bare server root (e.g. "http://host:8088") since BuildAriEventsUri and the AMI
        // TCP connection below both derive their own paths/host directly from it.
        this.httpClient = new HttpClient
        {
            BaseAddress = new Uri(new Uri(asteriskOptions.BaseUrl.TrimEnd('/') + "/"), "ari/")
        };

        string credentials = Convert.ToBase64String(
            Encoding.UTF8.GetBytes($"{asteriskOptions.Username}:{asteriskOptions.Password}"));

        this.httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Basic", credentials);

        this.apiClient = new RESTFulApiFactoryClient(this.httpClient);

        this.ariEvents = new Subject<JsonElement>();
        this.amiEvents = new Subject<IReadOnlyDictionary<string, string>>();

        // Independent reconnect loops per §5.9 — a dropped AMI connection must not kill the ARI stream.
        _ = this.RunWithReconnectAsync("ARI", this.ConnectAriEventsAsync, this.disposal.Token);

        // AMI only adds call center events, so an app without an AMI user does without it.
        if (string.IsNullOrWhiteSpace(asteriskOptions.AmiUsername))
        {
            this.logger.LogInformation(
                "Ringly: no AMI user is set, so AMI call center events are off.");
        }
        else
        {
            _ = this.RunWithReconnectAsync("AMI", this.ConnectAmiEventsAsync, this.disposal.Token);
        }
    }

    public void Dispose()
    {
        if (this.disposal.IsCancellationRequested)
        {
            return;
        }

        this.disposal.Cancel();
        this.httpClient.Dispose();
    }

    private async Task RunWithReconnectAsync(
        string connectionName,
        Func<CancellationToken, Task> connectAsync,
        CancellationToken cancellationToken)
    {
        TimeSpan delay = InitialReconnectDelay;

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await connectAsync(cancellationToken);
                delay = InitialReconnectDelay;

                this.logger.LogWarning(
                    "Ringly: Asterisk closed the {ConnectionName} connection. Trying again in {Delay} s.",
                    connectionName,
                    delay.TotalSeconds);
            }
            catch (Exception) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                // Not business-exception handling: it keeps the reconnect loop alive, and says why
                // calls and events are not arriving.
                this.logger.LogWarning(
                    exception,
                    "Ringly: no {ConnectionName} connection to Asterisk at {BaseUrl}. Reason: {Reason} | " +
                        "Trying again in {Delay} s.",
                    connectionName,
                    this.asteriskOptions.BaseUrl,
                    exception.Message,
                    delay.TotalSeconds);
            }

            await Task.Delay(delay, cancellationToken)
                .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

            delay = TimeSpan.FromSeconds(
                Math.Min(delay.TotalSeconds * 2, MaxReconnectDelay.TotalSeconds));
        }
    }

    private async Task ConnectAriEventsAsync(CancellationToken cancellationToken)
    {
        using var webSocket = new ClientWebSocket();
        await webSocket.ConnectAsync(BuildAriEventsUri(this.asteriskOptions), cancellationToken);
        this.logger.LogInformation("Ringly: connected to Asterisk (ARI).");

        var buffer = new byte[8192];

        while (webSocket.State == WebSocketState.Open)
        {
            using var messageStream = new MemoryStream();
            WebSocketReceiveResult receiveResult;

            do
            {
                receiveResult = await webSocket.ReceiveAsync(buffer, cancellationToken);
                messageStream.Write(buffer, 0, receiveResult.Count);
            }
            while (!receiveResult.EndOfMessage);

            messageStream.Seek(0, SeekOrigin.Begin);

            JsonElement ariEvent = await JsonSerializer.DeserializeAsync<JsonElement>(
                messageStream,
                cancellationToken: cancellationToken);

            this.ariEvents.OnNext(ariEvent);
        }
    }

    private async Task ConnectAmiEventsAsync(CancellationToken cancellationToken)
    {
        string host = new Uri(this.asteriskOptions.BaseUrl).Host;

        using var tcpClient = new TcpClient();
        await tcpClient.ConnectAsync(host, this.asteriskOptions.AmiPort, cancellationToken);

        await using NetworkStream stream = tcpClient.GetStream();
        var writer = new StreamWriter(stream) { NewLine = "\r\n", AutoFlush = true };
        var reader = new StreamReader(stream);

        await writer.WriteAsync(
            $"Action: Login\r\nUsername: {this.asteriskOptions.AmiUsername}\r\n" +
            $"Secret: {this.asteriskOptions.AmiSecret}\r\n\r\n");

        var currentBlock = new Dictionary<string, string>();
        bool isLoggedIn = false;
        string? line;

        while ((line = await reader.ReadLineAsync(cancellationToken)) is not null)
        {
            if (line.Length == 0)
            {
                if (currentBlock.Count > 0)
                {
                    isLoggedIn = isLoggedIn || this.ReadAmiLoginResponse(currentBlock);
                    this.amiEvents.OnNext(currentBlock);
                    currentBlock = new Dictionary<string, string>();
                }

                continue;
            }

            int separatorIndex = line.IndexOf(':');

            if (separatorIndex > 0)
            {
                currentBlock[line[..separatorIndex].Trim()] = line[(separatorIndex + 1)..].Trim();
            }
        }
    }

    private bool ReadAmiLoginResponse(IReadOnlyDictionary<string, string> response)
    {
        if (!response.TryGetValue("Response", out string? outcome))
        {
            return false;
        }

        if (outcome != "Success")
        {
            throw new InvalidOperationException(
                $"Asterisk refused the AMI user \"{this.asteriskOptions.AmiUsername}\". " +
                    "Check AmiUsername and AmiSecret against manager.conf.");
        }

        this.logger.LogInformation("Ringly: connected to Asterisk (AMI).");

        return true;
    }

    private static Uri BuildAriEventsUri(AsteriskOptions asteriskOptions)
    {
        var baseUri = new Uri(asteriskOptions.BaseUrl);

        var eventsUriBuilder = new UriBuilder(baseUri)
        {
            Scheme = baseUri.Scheme == "https" ? "wss" : "ws",
            Path = "/ari/events",
            Query =
                $"app={Uri.EscapeDataString(asteriskOptions.StasisAppName)}" +
                $"&api_key={Uri.EscapeDataString(asteriskOptions.Username)}:{Uri.EscapeDataString(asteriskOptions.Password)}"
        };

        return eventsUriBuilder.Uri;
    }

    private static readonly Func<string, ValueTask<string>> PassThroughDeserialization =
        content => ValueTask.FromResult(content ?? string.Empty);

    private async ValueTask<T> GetAsync<T>(string relativeUrl) =>
        await this.apiClient.SendHttpRequestAsync<T>(
            method: "GET",
            relativeUrl: relativeUrl,
            cancellationToken: CancellationToken.None);

    private async ValueTask<T> PostAsync<T>(string relativeUrl) =>
        await this.apiClient.SendHttpRequestAsync<T>(
            method: "POST",
            relativeUrl: relativeUrl,
            cancellationToken: CancellationToken.None);

    private async ValueTask PostAsync(string relativeUrl) =>
        await this.apiClient.SendHttpRequestAsync(
            method: "POST",
            relativeUrl: relativeUrl,
            cancellationToken: CancellationToken.None,
            deserailizationFunction: PassThroughDeserialization);

    private async ValueTask DeleteAsync(string relativeUrl) =>
        await this.apiClient.SendHttpRequestAsync(
            method: "DELETE",
            relativeUrl: relativeUrl,
            cancellationToken: CancellationToken.None,
            deserailizationFunction: PassThroughDeserialization);

    private async ValueTask PutAsync(string relativeUrl) =>
        await this.apiClient.SendHttpRequestAsync(
            method: "PUT",
            relativeUrl: relativeUrl,
            cancellationToken: CancellationToken.None,
            deserailizationFunction: PassThroughDeserialization);

    private async ValueTask PutAsync<T>(string relativeUrl, T content) =>
        await this.apiClient.SendHttpRequestAsync<T, string>(
            method: "PUT",
            relativeUrl: relativeUrl,
            content: content,
            // RESTFulSense defaults to "text/json", which Asterisk's ARI HTTP server rejects
            // outright ("failed field value validation") — confirmed against the real endpoint.
            mediaType: "application/json",
            deserializationFunction: PassThroughDeserialization);

    private async ValueTask PostAsync<T>(string relativeUrl, T content) =>
        await this.apiClient.SendHttpRequestAsync<T, string>(
            method: "POST",
            relativeUrl: relativeUrl,
            content: content,
            mediaType: "application/json",
            deserializationFunction: PassThroughDeserialization);
}
