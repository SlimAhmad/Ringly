<p align="center">
  <img src="assets/ringly-icon-128.png" alt="Ringly" width="64" height="64">
</p>

# Getting Started

A small web app that makes phones, rings them, and puts callers in a queue, against a local
Asterisk. You need the .NET 11 SDK and Docker. For Twilio and everything else, see the docs
linked from the [README](../README.md).

## 1. Start Asterisk

```bash
git clone https://github.com/SlimAhmad/Ringly
cd Ringly/docker
docker compose up -d
```

This gives you Asterisk 23.4.1 on `localhost:8088`, with test phones already set up
(extension `1000`, password `ringly-dev-1000`, and four more). See
[docker/README.md](../docker/README.md). If you run your own Asterisk, skip this and use
its address and users in step 3.

## 2. Create an app

```bash
dotnet new web -n MyCalls
cd MyCalls
dotnet add package Ringly.CallCenter.Asterisk
```

`Ringly.CallCenter.Asterisk` brings `Ringly.Asterisk` and the contracts with it. Until the
packages are on NuGet, reference the project instead:
`dotnet add reference ../Ringly/Ringly.CallCenter.Asterisk`.

## 3. Register Ringly

Replace `Program.cs` with this. It is the whole app:

```csharp
using Ringly.Abstractions;
using Ringly.Abstractions.Models;
using Ringly.CallCenter.Abstractions;
using Ringly.CallCenter.Abstractions.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRinglyAsterisk(builder.Configuration.GetSection("Asterisk"))
    .UseInMemoryStores()
    .AddCallCenter();

var app = builder.Build();

// Makes a phone for a client: an extension and a password to sign in with.
app.MapPost("/phones/{clientId:guid}", async (
    Guid clientId,
    ICallProvisioningService provisioningService,
    ISipCredentialsStore credentialsStore) =>
{
    SipCredentials credentials = await provisioningService.AddClientCredentialsAsync(clientId);
    await credentialsStore.AddAsync(credentials);

    return credentials;
});

// Rings two phones and connects them.
app.MapPost("/calls", async (string from, string to, ICallProvider callProvider) =>
    await callProvider.StartCallSessionAsync(
        partyA: new CallParticipant { SipExtension = from },
        partyB: new CallParticipant { SipExtension = to }));

// Makes a queue that callers can wait in.
app.MapPost("/queues/{name}", async (string name, ICallCenterProvider callCenterProvider) =>
    await callCenterProvider.CreateQueueAsync(new QueueConfig { Name = name }));

// Rings a client's phone and puts them in the queue.
app.MapPost("/queues/{name}/callers/{clientId:guid}", async (
    string name,
    Guid clientId,
    ICallProvider callProvider) =>
        await callProvider.RouteToQueueAsync(clientId, name));

app.Run();
```

Add the settings to `appsettings.json`:

```json
"Asterisk": {
  "BaseUrl": "http://localhost:8088",
  "Username": "ringly",
  "Password": "ringly-dev-ari",
  "StasisAppName": "ride_hailing_app",
  "DialplanContext": "ride_hailing",
  "AmiUsername": "ringly",
  "AmiSecret": "ringly-dev-ami"
}
```

These are the local stack's own test users. Keep real passwords out of `appsettings.json`:
use environment variables (`Asterisk__Password`) or a secret store.

## 4. Try it

```bash
dotnet run --urls http://localhost:5000
```

```bash
curl -X POST http://localhost:5000/phones/7f1c9d52-3c1e-4a53-9d0b-0f6f3f5b8a11
curl -X POST http://localhost:5000/queues/support
curl -X POST "http://localhost:5000/calls?from=1000&to=1001"
```

The last one rings the two test phones, so sign in to both first: use any SIP phone app, or
one of the [sample apps](../samples).

## If something is wrong

- **`/calls` answers 500 and the log says `Allocation failed`:** that is Asterisk's way of saying
  the phone isn't signed in.
- **A setting is missing or wrong:** the app doesn't start, and the error names the setting.
- **Asterisk can't be reached:** the log says so, with the address and the reason, and Ringly
  keeps trying. It logs `connected to Asterisk (ARI)` once it is through.
- **The AMI user is refused:** the log says which user. AMI only adds call center events, so
  leave `AmiUsername` empty if you don't need them.

## What the registration sets up

| You write | You can inject |
|---|---|
| `AddRinglyAsterisk(...)` | `ICallProvider`, `ICallProvisioningService` |
| `.UseInMemoryStores()` | `ISipCredentialsStore`, `IQueueRegistry` |
| `.AddCallCenter()` | `ICallCenterProvider` |

`UseInMemoryStores()` forgets everything when the app restarts. For a real app, write the two
small classes that save to your own database, and use them instead:

```csharp
builder.Services.AddRinglyAsterisk(builder.Configuration.GetSection("Asterisk"))
    .UseSipCredentialsStore<SqlSipCredentialsStore>()
    .UseQueueRegistry<SqlQueueRegistry>()
    .AddCallCenter();
```

The Web API sample has both, saving to SQL Server:
[SqlSipCredentialsStore](../samples/Ringly.Samples.WebApi/SqlSipCredentialsStore.cs) and
[SqlQueueRegistry](../samples/Ringly.Samples.WebApi/SqlQueueRegistry.cs).

Anything you register yourself before calling `AddRinglyAsterisk`, such as your own
`ILoggingBroker`, is kept.

To use Twilio instead, swap the packages and call `AddRinglyTwilio(...)`. The interfaces your
app uses stay the same. See [call-provider.md](call-provider.md).

## Next steps

- [docs/call-provider.md](call-provider.md) — `ICallProvider` on Asterisk and Twilio
- [docs/call-center.md](call-center.md) — queues and transfers
- [docs/trunking.md](trunking.md) — PSTN trunking, spend limits, masked calling
- [docs/client.md](client.md) — calling from inside an app
- [docs/storage.md](storage.md) — call recording storage
- [docs/ai-agent.md](ai-agent.md) — AI voice agents (Twilio ConversationRelay)
