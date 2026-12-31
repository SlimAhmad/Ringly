# Ringly.Samples.Maui

A phone app for Android and Windows, with voice and video calls. See
[docs/client.md](../../docs/client.md).

`MauiProgram.cs` sets the phone up in one call, `AddRinglyPhone(...).UseMaui()`. Everything under
`Platforms/` and in `CallPage.Video.cs` is there only for video: an app that makes voice calls doesn't
need it.

## Before you start

1. Start the local phone server: `cd docker && docker compose up -d`.
2. For a real Android phone, run `docker/update-network-ip.ps1` from the repo root. It writes your
   computer's address into `MauiProgram.cs` and the TURN server's settings. The emulator and Windows
   work without it.

## Build and run

```bash
dotnet workload install maui          # or maui-android, on Linux
dotnet build -f net11.0-android -r android-arm64
dotnet build -f net11.0-android -r android-x64 -t:Run    # in an emulator
dotnet build -f net11.0-windows10.0.19041.0              # on Windows
```

On .NET 10 the Windows build failed on the command line with `NU1102 … Mono.win-x64`, a
[MAUI bug](https://github.com/dotnet/maui/issues/32968), and worked in Visual Studio. It hasn't been
tried again on .NET 11.

## Try a call

Sign in as `1000` with the password `ringly-dev-1000`, and call `600` to hear yourself.

For a call between two people, sign in on a second device, or in one of the
[other samples](../README.md), as `1001` with `ringly-dev-1001`. Then call `*1001` from the first.

`1002` reaches an AI voice agent if you set one up, see
[docker/README.md](../../docker/README.md#dograh-ai-agent-row-38c-opt-in).

## From another network

See [docker/README.md](../../docker/README.md#tunneling-for-a-real-remote-device-opt-in).

## What has been checked

The Android app builds. The phone underneath it, shared with the Avalonia sample, is tested against a
real Asterisk. This version of the app hasn't been tried on a phone or on Windows yet.
