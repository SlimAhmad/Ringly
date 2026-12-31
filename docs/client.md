# Phones in Your App

Ringly gives an app a working phone in one line: signing in, calling, answering, microphone,
speaker, echo cancelling and ringtones. The same `IRinglyPhone` works in MAUI, Avalonia and
Blazor, so a screen written for one reads the same in the others.

| Your app | Package | Setup |
|---|---|---|
| MAUI, MAUI Blazor Hybrid | `Ringly.Client.Maui` | `AddRinglyPhone(...).UseMaui()` |
| Avalonia | `Ringly.Client.Avalonia` | `AddRinglyPhone(...).UseAvalonia()` |
| Blazor WebAssembly, Blazor Server | `Ringly.Client.Blazor` | `AddRinglyPhone(...)` |
| Console, WPF, a service | `Ringly.Client.Audio` | `AddRinglyPhone(...)` |

Until the packages are on NuGet, reference the project instead, as in
[getting-started.md](getting-started.md).

The phone signs in to your phone server with an extension and a password. The server makes those,
see [getting-started.md](getting-started.md) and [call-provider.md](call-provider.md).

## MAUI

```csharp
builder.Services.AddRinglyPhone(options => options.Server = "wss://calls.example.com/ws")
    .UseMaui();
```

Then take `IRinglyPhone` in a page's constructor and bind to it. MAUI asks for the microphone at the
first call.

- **Android**: add `RECORD_AUDIO`, `MODIFY_AUDIO_SETTINGS` and `INTERNET` to `AndroidManifest.xml`.
- **iPhone**: add `NSMicrophoneUsageDescription` to `Info.plist`. The iPhone hasn't been tried yet.

## Avalonia

```csharp
services.AddRinglyPhone(options => options.Server = "wss://calls.example.com/ws")
    .UseAvalonia();
```

Set `IRinglyPhone` as the `DataContext` of your window. Android and iPhone apps ask for the
microphone from their own code: pass that as `UseAvalonia(requestMicrophoneAsync)`.

## Blazor

```csharp
builder.Services.AddRinglyPhone(options => options.Server = "wss://calls.example.com/ws");
```

```razor
@using Ringly.Client
@using Ringly.Client.Blazor
@inject IRinglyPhone Phone

<RinglyPhoneView Context="phone">
    <p>@phone.State @phone.RemoteExtension</p>

    @if (phone.IsRinging)
    {
        <button @onclick="() => Phone.AnswerAsync().AsTask()">Answer</button>
    }
</RinglyPhoneView>
```

`RinglyPhoneView` draws its content again whenever the phone changes. The call runs in the browser
itself, over WebRTC, so no sound passes through your server. Each open page has its own phone.

- `Server` is the address as the **browser** reaches it, and has to start with `wss://` or `ws://`.
- Browsers allow the microphone only on `https` pages and on `localhost`. An `https` page can only
  reach a `wss://` server.
- In Blazor Server and Blazor Web Apps, the component needs an interactive render mode.
- For video, call with `includeVideo: true` and put `<RinglyVideo />` (the other side) and
  `<RinglyVideo IsLocal="true" />` (your own camera) on the page.
- Tested in Chromium. Safari and Firefox haven't been tried yet.

## Using the phone

```csharp
if (!await phone.SignInAsync("1000", "the password"))
{
    // phone.ErrorMessage says why, in words for the person using the app.
}

await phone.CallAsync("1001");
await phone.SetMutedAsync(true);
await phone.SendDigitsAsync("1");   // "press 1 for sales"
await phone.HangUpAsync();
```

Methods don't throw for everyday trouble such as a wrong password, no answer or a refused microphone.
They return `false`, and `ErrorMessage` says what happened.

| To show | Bind to |
|---|---|
| The right screen | `IsSignedOut`, `IsReady`, `IsCalling`, `IsRinging`, `IsInCall`, `HasCall`, or `State` |
| Who the call is with, and since when | `RemoteExtension`, `AnsweredDate` |
| Buttons | `IsMuted`, `HasLoudspeaker`, `IsLoudspeakerOn`, `IncludesVideo`, `IsVideoMuted` |
| What went wrong | `ErrorMessage` |

`HangUpAsync` also cancels a call that is still ringing, and declines an incoming one.

If the network or the server goes away, the phone keeps trying to sign in again and says so in
`ErrorMessage`.

## Settings

| Setting | What it does |
|---|---|
| `Server` | Where the phone server listens. `wss://…/ws` is SIP over a web socket and passes most firewalls. Outside the browser, `calls.example.com:5060` uses UDP |
| `IceServerUrls`, `IceServerUsername`, `IceServerCredential` | STUN and TURN servers. Phones outside the server's own network usually need one, or calls connect in silence |
| `PlayRingtones` | On by default. Turn it off to play your own |

Outside Blazor, `.ConfigureAudio(audio => audio.EchoCancelling = false)` turns echo cancelling and
noise reduction off.

A TURN password in an app or on a page can be read by whoever uses it. Give each phone a short-lived
one in production.

## Video outside Blazor

Register your camera as SIPSorcery's `IVideoSource` and your decoder as `IVideoSink`, and Ringly picks
them up. [Ringly.Samples.Maui](../samples/Ringly.Samples.Maui) does this for Windows and Android.

## Building your own phone

`IRinglyPhone` sits on parts you can replace by registering your own:

- `ICallClient` (`Ringly.Client.Abstractions`) signs in and carries calls. `SipSorceryCallClient` in
  `Ringly.Client.SipSorcery` is the one used outside the browser. It needs an `IAudioSource` and an
  `IAudioSink`, which `Ringly.Client.Audio` brings.
- `IPhonePlatform` (`Ringly.Client`) asks for the microphone and updates the screen on the right thread.
- `IRingtonePlayer` (`Ringly.Client`) plays the ringtones.
