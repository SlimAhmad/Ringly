# Call Provider

`Ringly.Abstractions` defines the core calling contracts every backend implements.
Your app depends on these interfaces, not on Asterisk or Twilio directly.

```csharp
public partial interface ICallProvider
{
    ValueTask<CallSession> StartCallSessionAsync(CallParticipant partyA, CallParticipant partyB);

    // Cold support entry point — customer taps "contact support" with no active call
    // in progress. NOT for escalating an already-connected call.
    ValueTask<CallSession> RouteToQueueAsync(Guid customerId, string queueName);
}

public partial interface ICallProvisioningService
{
    ValueTask<SipCredentials> AddClientCredentialsAsync(Guid clientId);
}

// Where phone credentials are kept. InMemorySipCredentialsStore ships for trying things out;
// a real app writes its own, see docs/getting-started.md.
public interface ISipCredentialsStore
{
    ValueTask<SipCredentials?> RetrieveByClientIdAsync(Guid clientId);
    ValueTask AddAsync(SipCredentials credentials);
    ValueTask RemoveByClientIdAsync(Guid clientId);
}
```

Key models: `CallParticipant { Guid Id; string SipExtension }`,
`CallSession { Guid CallSessionId; string BridgeId; Guid TripId; string CustomerChannelId }`,
`SipCredentials { Guid ClientId; string Extension; string Password }`.

`RouteToQueueAsync` needs `IQueueRegistry` too (from `Ringly.CallCenter.Abstractions`)
— see [call-center.md](call-center.md).

## Asterisk — `Ringly.Asterisk`

```bash
dotnet add package Ringly.Asterisk
```

```csharp
services.AddRinglyAsterisk(options =>
{
    options.BaseUrl = "http://localhost:8088";
    options.Username = "ringly";
    options.Password = "ringly-dev-ari";
    options.StasisAppName = "ride_hailing_app";
    options.DialplanContext = "ride_hailing";
    options.UseWebRtcTransport = true;   // set false for plain SIP/UDP clients
    options.AmiUsername = "ringly";      // leave empty to do without call center events
    options.AmiSecret = "ringly-dev-ami";
})
.UseInMemoryStores();
```

It also takes a configuration section:
`services.AddRinglyAsterisk(configuration.GetSection("Asterisk"))`. Missing settings stop the
app at startup with a message that names them.

This registers `ICallProvider` and `ICallProvisioningService`, and one shared connection to
Asterisk, which logs when it connects, drops or is refused.

`CallProvisioningService` (implements `ICallProvisioningService`) generates a random
6-digit extension + password and provisions it against Asterisk's dynamic PJSIP
config. This needs the realtime Postgres backend (see
[docker/README.md](../docker/README.md)), and `AsteriskOptions.DatabaseConnectionString`
pointing at it. The default is the local stack's database.

Usage:

```csharp
CallSession session = await callProvider.StartCallSessionAsync(
    new CallParticipant { SipExtension = "1000" },
    new CallParticipant { SipExtension = "1001" });

SipCredentials credentials = await provisioningService.AddClientCredentialsAsync(clientId);
```

Full walkthrough (including `RouteToQueueAsync`): [getting-started.md](getting-started.md).

## Twilio — `Ringly.Twilio`

```bash
dotnet add package Ringly.Twilio
```

```csharp
services.AddRinglyTwilio(options =>
{
    options.AccountSid = "AC...";
    options.AuthToken = "...";
    options.DefaultCallerId = "+15551234567"; // a number your Twilio account owns/verifies
})
.UseInMemoryStores();
```

`StartCallSessionAsync` dials both parties into a freshly-named Twilio conference
(auto-created on first dial-in, no separate "create conference" step).
`RouteToQueueAsync` dials the customer straight into a conference named after the
queue — Twilio's implementation needs no `IQueueRegistry` at all, unlike Asterisk's
(see [call-center.md](call-center.md) for why).

### Inbound webhooks

Twilio delivers call status events as inbound HTTP webhooks, not a persistent
connection. `TwilioWebhookController` receives them. `AddRinglyTwilio` has already registered
what it needs, and it checks signatures with the same Auth Token:

```csharp
// Program.cs — Ringly.Twilio needs FrameworkReference Microsoft.AspNetCore.App,
// already set on the package; your host just needs to discover the controller.
builder.Services.AddControllers();

var app = builder.Build();
app.MapControllers();
```

Exposes `POST /webhooks/twilio/voice` — point your Twilio phone number's voice
webhook (or a TwiML `<Connect action="...">`) at
`https://your-host/webhooks/twilio/voice`. Every request's `X-Twilio-Signature` is
verified before anything is trusted; invalid signatures get a `403`. Valid events
are published to `ITwilioCallEventStream.Events` (`IObservable<CallEvent>`) — your
app subscribes to react to them.
