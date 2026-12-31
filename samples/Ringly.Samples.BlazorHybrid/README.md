# Ringly.Samples.BlazorHybrid

The same phone as [`Ringly.Samples.Maui`](../Ringly.Samples.Maui), for Android and Windows, with a
Razor screen instead of XAML. It also has a "Request support" flow, an agent console, departments and
recordings, which call `Ringly.Samples.WebApi`.

`MauiProgram.cs` sets the phone up in one call, `AddRinglyPhone(...).UseMaui()`. The camera code for
video calls is linked from `Ringly.Samples.Maui`. See [docs/client.md](../../docs/client.md).

## Prerequisites

```bash
cd ../../docker && docker compose up -d   # local phone server
```

Two SIP extensions to register as — the docker stack seeds both directly, so
no provisioning step is needed for a basic call test:

| Extension | Password |
|---|---|
| `1000` | `ringly-dev-1000` |
| `1001` | `ringly-dev-1001` |

`Ringly.Samples.WebApi` running (`dotnet run` from that sample) if you want to
use the "Request support"/agent-console flows.

## A real Android phone

Run `docker/update-network-ip.ps1` from the repo root. It writes your computer's address into
`MauiProgram.cs` and the TURN server's settings. The emulator and Windows work without it.

## Styling

Tailwind CSS v4. After editing any `.razor` markup, regenerate `wwwroot/app.css`:

```bash
npm install        # first time only
npm run build:css  # one-shot
npm run watch:css   # watches for changes while developing
```

## Build

```bash
dotnet build -f net11.0-android -r android-arm64
dotnet build -f net11.0-windows10.0.19041.0      # on Windows
```

See [`Ringly.Samples.Maui`'s README](../Ringly.Samples.Maui/README.md#build-and-run) for the workload
and a known problem with the Windows build.

## Walkthrough

1. Sign in as `1000` with the password `ringly-dev-1000`, and call `600` to hear yourself.
2. Sign in as `1001` with `ringly-dev-1001` on a second device or in another sample.
3. Call `*1001` from the first with **Audio call** or **Video call**, and answer on the second.

On Windows your own camera shows through a native `CameraView` over the page (`MainPage.xaml`). On
Android it is drawn into the page as pictures, like the other side's video.

**Support/agent console**: same flow as `Ringly.Samples.BlazorServer`'s own
README describes — see that for the full walkthrough (including the
`agentAppName` == SIP extension convention), identical on this sample. Full
technical details: [WebApi README](../Ringly.Samples.WebApi/README.md#customer-support-walkthrough).

## What has been checked

The Android app builds. This version hasn't been tried on a phone or on Windows yet.
