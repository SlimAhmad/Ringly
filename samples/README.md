# Ringly Samples

Runnable apps, one per kind of app. They use the library's projects directly rather than its NuGet
packages, and have their own solution, `samples/Samples.slnx`.

| Sample | App | Shows |
|---|---|---|
| [`Ringly.Samples.WebApi`](Ringly.Samples.WebApi) | ASP.NET Core API, Asterisk | The server side: making extensions, queues, starting calls, agents, recordings |
| [`Ringly.Samples.Console`](Ringly.Samples.Console) | Console, Twilio | The same interfaces with another backend |
| [`Ringly.Samples.Avalonia`](Ringly.Samples.Avalonia) | Avalonia (Windows, macOS, Linux) | The smallest desktop phone |
| [`Ringly.Samples.BlazorWebAssembly`](Ringly.Samples.BlazorWebAssembly) | Blazor WebAssembly | The smallest phone in a browser, with video |
| [`Ringly.Samples.BlazorServer`](Ringly.Samples.BlazorServer) | Blazor Server | A phone in the browser, plus customer support, an agent console, departments and recordings |
| [`Ringly.Samples.Maui`](Ringly.Samples.Maui) | MAUI (Android, Windows) | A phone app, with video |
| [`Ringly.Samples.BlazorHybrid`](Ringly.Samples.BlazorHybrid) | MAUI Blazor Hybrid (Android, Windows) | The same in Razor, plus the support and agent screens |

[docs/client.md](../docs/client.md) explains the phone they share.

## Try a call

Start the local phone server:

```bash
cd docker
docker compose up -d
```

Start two phones, for example these two:

```bash
dotnet run --project samples/Ringly.Samples.Avalonia
dotnet run --project samples/Ringly.Samples.BlazorWebAssembly   # http://localhost:5260
```

Sign in to one as `1000` with the password `ringly-dev-1000`, and to the other as `1001` with
`ringly-dev-1001`. Then call `*1001` from the first. With only one phone, call `600` to hear yourself.

`*` and an extension rings that phone directly. An extension without `*` goes through
`Ringly.Samples.WebApi`, which has to be running, see
[docker/README.md](../docker/README.md#numbers-to-call).

## What else each one needs

- The support, agent, department and recording screens call `Ringly.Samples.WebApi`, which also needs
  SQL Server LocalDB, see its own README.
- The console sample needs a real Twilio account.
- The MAUI samples need a MAUI workload, and are built per platform, see their READMEs.
