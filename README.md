<p align="center">
  <img src="docs/assets/ringly-icon-512.png" alt="Ringly" width="128" height="128">
</p>

# Ringly

Ringly is a pluggable, real-time calling library for .NET apps. It gives you a
stable set of interfaces for call handling, call centers, SIP trunking, client-side
calling, recording storage, and AI voice agents — and lets you swap the backend that
implements them (Asterisk, Twilio, self-hosted, managed) without touching your app
code.

Built following [The Standard](https://github.com/hassanhabib/The-Standard)'s
layered architecture and TDD discipline.

## Why "pluggable"

Every capability is defined as an interface in an `*.Abstractions` package, with one
or more backend packages implementing it:

| Interface | Asterisk | Twilio |
|---|---|---|
| `ICallProvider` (start a call, route to a queue) | `Ringly.Asterisk` | `Ringly.Twilio` |
| `ICallCenterProvider` (queues, transfers) | `Ringly.CallCenter.Asterisk` | `Ringly.CallCenter.Twilio` |
| `ISipTrunkProvider` (PSTN trunking, spend limits) | `Ringly.Trunking.Asterisk` | — |
| `IAiVoiceAgentProvider` (AI voice agents) | — | `Ringly.AiAgent.Twilio` |

Your app depends on the `*.Abstractions` interface and picks a backend package at
startup, via ordinary DI registration. Nothing else in your app needs to know or
care which backend is behind it.

## Architecture

Packages follow The Standard's layering:

- **Brokers** (`IAsteriskBroker`, `ITwilioBroker`, `ISipTrunkBroker`, ...) — thin
  wrappers over the real external API/protocol (Asterisk ARI/AMI, Twilio REST API).
  Not unit-tested; verified against the real thing.
- **Foundation services** (`AsteriskCallFoundationService`, `TwilioCallProvider`, ...)
  — one broker each, validation + exception mapping, fully unit-tested. These are
  what implement the public `*.Abstractions` interfaces.
- **Processing / Orchestration services** — compose multiple foundation services for
  higher-level flows (e.g. `MaskedCallOrchestrationService`, `RecordingOrchestrationService`).

## Packages

| Package | Purpose | Docs |
|---|---|---|
| `Ringly.Abstractions` | Core contracts: `ICallProvider`, `ICallProvisioningService`, `ISipCredentialsStore` | [docs/call-provider.md](docs/call-provider.md) |
| `Ringly.Asterisk` | Asterisk/ARI+AMI implementation of the core contracts | [docs/call-provider.md](docs/call-provider.md) |
| `Ringly.Twilio` | Twilio implementation of the core contracts + inbound webhook receiver | [docs/call-provider.md](docs/call-provider.md) |
| `Ringly.CallCenter.Abstractions` | `ICallCenterProvider`, `IQueueRegistry` — queues and transfers | [docs/call-center.md](docs/call-center.md) |
| `Ringly.CallCenter.Asterisk` | Asterisk implementation (holding bridges) | [docs/call-center.md](docs/call-center.md) |
| `Ringly.CallCenter.Twilio` | Twilio implementation (TaskRouter TaskQueues) | [docs/call-center.md](docs/call-center.md) |
| `Ringly.Trunking.Abstractions` | `ISipTrunkProvider` — PSTN trunking, spend/concurrency limits | [docs/trunking.md](docs/trunking.md) |
| `Ringly.Trunking.Asterisk` | Asterisk implementation, masked-call orchestration, spend alerting | [docs/trunking.md](docs/trunking.md) |
| `Ringly.Client.Maui` | A phone for MAUI apps | [docs/client.md](docs/client.md) |
| `Ringly.Client.Avalonia` | A phone for Avalonia apps | [docs/client.md](docs/client.md) |
| `Ringly.Client.Blazor` | A phone in the browser, for Blazor WebAssembly and Blazor Server | [docs/client.md](docs/client.md) |
| `Ringly.Client.Audio` | The microphone, speaker, echo cancelling and ringtones behind the first two, usable in any .NET app | [docs/client.md](docs/client.md) |
| `Ringly.Client` | `IRinglyPhone`, which all of them share | [docs/client.md](docs/client.md) |
| `Ringly.Client.Abstractions` | `ICallClient`, for building your own phone | [docs/client.md](docs/client.md) |
| `Ringly.Client.SipSorcery` | `ICallClient` on SIPSorcery | [docs/client.md](docs/client.md) |
| `Ringly.Storage.Abstractions` | `IRecordingStorageProvider` — call recording storage | [docs/storage.md](docs/storage.md) |
| `Ringly.Storage.AzureBlob` | Azure Blob Storage implementation | [docs/storage.md](docs/storage.md) |
| `Ringly.AiAgent.Abstractions` | `IAiVoiceAgentProvider` — AI voice agent sessions | [docs/ai-agent.md](docs/ai-agent.md) |
| `Ringly.AiAgent.Twilio` | Twilio ConversationRelay implementation | [docs/ai-agent.md](docs/ai-agent.md) |

## Prerequisites

- .NET 11 SDK
- To build all of `Ringly.slnx`, the `maui-android` workload and the Android SDK
- Docker Desktop (optional — only needed to run a local Asterisk/coturn/Dograh dev
  stack for testing; see [docker/README.md](docker/README.md))

## Getting started

```csharp
builder.Services.AddRinglyAsterisk(builder.Configuration.GetSection("Asterisk"))
    .UseInMemoryStores()
    .AddCallCenter();
```

That is the whole server setup: inject `ICallProvider`, `ICallProvisioningService` and
`ICallCenterProvider` where you need them. For Twilio, call `AddRinglyTwilio(...)` instead.

For a phone in your app, the setup is one line too. In MAUI:

```csharp
builder.Services.AddRinglyPhone(options => options.Server = "wss://calls.example.com/ws")
    .UseMaui();
```

Avalonia and Blazor work the same way, see [docs/client.md](docs/client.md).

**[docs/getting-started.md](docs/getting-started.md)** builds a small app that makes phones,
rings them and queues callers. Each package group also has its own page, see the table above.

## Sample apps

**[samples/](samples)** has seven runnable apps: an ASP.NET Core API on Asterisk, a console app on
Twilio, and phones in MAUI, MAUI Blazor Hybrid, Avalonia, Blazor WebAssembly and Blazor Server. See
[samples/README.md](samples/README.md).

## Local development stack

`docker/README.md` documents a full local Asterisk + coturn (STUN/TURN) stack, plus
an optional self-hosted Dograh AI agent stack, for testing against the real thing
rather than mocks:

```bash
cd docker
docker compose up -d
```

## Releasing

All packages share the version in `Directory.Build.props`. Raise it, then:

```bash
dotnet pack Ringly.slnx -c Release -o packages
dotnet nuget push "packages/*.nupkg" --source https://api.nuget.org/v3/index.json --api-key YOUR_KEY
```
