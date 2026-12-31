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

Every capability is defined as an interface in `Ringly.Abstractions`, with one or more
backend packages implementing it:

| Interface | Asterisk | Twilio |
|---|---|---|
| `ICallProvider` (start a call, route to a queue) | `Ringly.Asterisk` | `Ringly.Twilio` |
| `ICallCenterProvider` (queues, transfers) | `Ringly.Asterisk` | `Ringly.Twilio` |
| `ISipTrunkProvider` (PSTN trunking, spend limits) | `Ringly.Asterisk` | — |
| `IAiVoiceAgentProvider` (AI voice agents) | — | `Ringly.Twilio` |

Your app depends on the interface and picks a backend package at
startup, via ordinary DI registration. Nothing else in your app needs to know or
care which backend is behind it.

## Architecture

Packages follow The Standard's layering:

- **Brokers** (`IAsteriskBroker`, `ITwilioBroker`, `ISipTrunkBroker`, ...) — thin
  wrappers over the real external API/protocol (Asterisk ARI/AMI, Twilio REST API).
  Not unit-tested; verified against the real thing.
- **Foundation services** (`AsteriskCallFoundationService`, `TwilioCallProvider`, ...)
  — one broker each, validation + exception mapping, fully unit-tested. These are
  what implement the public interfaces in `Ringly.Abstractions`.
- **Processing / Orchestration services** — compose multiple foundation services for
  higher-level flows (e.g. `MaskedCallOrchestrationService`, `RecordingOrchestrationService`).

## Packages

Nine packages. An app installs one or two of them, and NuGet brings the rest.

| Package | What it gives you | Docs |
|---|---|---|
| `Ringly.Asterisk` | Calls, extensions, queues, transfers and phone numbers on Asterisk | [calls](docs/call-provider.md), [queues](docs/call-center.md), [phone numbers](docs/trunking.md) |
| `Ringly.Twilio` | Calls, queues, transfers, AI voice agents and webhooks on Twilio | [calls](docs/call-provider.md), [queues](docs/call-center.md), [AI agents](docs/ai-agent.md) |
| `Ringly.Storage.AzureBlob` | Call recordings kept in Azure Blob Storage | [recordings](docs/storage.md) |
| `Ringly.Client.Maui` | A phone for MAUI apps | [phones](docs/client.md) |
| `Ringly.Client.Avalonia` | A phone for Avalonia apps | [phones](docs/client.md) |
| `Ringly.Client.Blazor` | A phone in the browser, for Blazor WebAssembly and Blazor Server | [phones](docs/client.md) |
| `Ringly.Client.Audio` | A phone for any other .NET app: SIP calls, microphone, speaker, echo cancelling and ringtones. The MAUI and Avalonia phones are built on it | [phones](docs/client.md) |
| `Ringly.Client` | `IRinglyPhone`, which every phone shares, and `ICallClient` for building your own | [phones](docs/client.md) |
| `Ringly.Abstractions` | The contracts every backend shares, to build a backend of your own | [calls](docs/call-provider.md) |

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
rings them and queues callers. Each part also has its own page, see the table above.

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
