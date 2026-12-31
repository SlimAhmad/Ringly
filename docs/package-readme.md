# Tarho

Real-time calling for .NET: a phone in your app, and the server side behind it, on Asterisk or Twilio.

## A phone in your app

```csharp
// MAUI, package Tarho.Client.Maui
builder.Services.AddTarhoPhone(options => options.Server = "wss://calls.example.com/ws")
    .UseMaui();
```

Use `Tarho.Client.Avalonia` with `.UseAvalonia()` in Avalonia, and `Tarho.Client.Blazor` with nothing
after it in Blazor WebAssembly and Blazor Server. Then use `ITarhoPhone` anywhere:

```csharp
await phone.SignInAsync("1000", "the password");
await phone.CallAsync("1001");
```

Microphone, speaker, echo cancelling and ringtones are included.

## The server side

```csharp
// Package Tarho.Asterisk
builder.Services.AddTarhoAsterisk(builder.Configuration.GetSection("Asterisk"))
    .UseInMemoryStores()
    .AddCallCenter();
```

This gives you `ICallProvider` to start calls, `ICallProvisioningService` to make extensions and
`ICallCenterProvider` for queues. Twilio works the same way with `AddTarhoTwilio(...)`.

## More

- [Getting started](https://github.com/SlimAhmad/Tarho/blob/main/docs/getting-started.md)
- [Phones for MAUI, Avalonia and Blazor](https://github.com/SlimAhmad/Tarho/blob/main/docs/client.md)
- [All packages](https://github.com/SlimAhmad/Tarho#packages)
- [Sample apps](https://github.com/SlimAhmad/Tarho/tree/main/samples)
