# Tarho Samples

Runnable apps, one per kind of app. They use the library's projects directly rather than its NuGet
packages, and have their own solution, `samples/Samples.slnx`.

| Sample | App | Shows |
|---|---|---|
| [`Tarho.Samples.WebApi`](Tarho.Samples.WebApi) | ASP.NET Core API, Asterisk | The server side: making extensions, queues, starting calls, agents, recordings |
| [`Tarho.Samples.Console`](Tarho.Samples.Console) | Console, Twilio | The same interfaces with another backend |
| [`Tarho.Samples.Avalonia`](Tarho.Samples.Avalonia) | Avalonia (Windows, macOS, Linux) | The smallest desktop phone |
| [`Tarho.Samples.BlazorWebAssembly`](Tarho.Samples.BlazorWebAssembly) | Blazor WebAssembly | The smallest phone in a browser, with video |
| [`Tarho.Samples.BlazorServer`](Tarho.Samples.BlazorServer) | Blazor Server | A phone in the browser, plus customer support, an agent console, departments and recordings |
| [`Tarho.Samples.Maui`](Tarho.Samples.Maui) | MAUI (Android, Windows) | A phone app, with video |
| [`Tarho.Samples.BlazorHybrid`](Tarho.Samples.BlazorHybrid) | MAUI Blazor Hybrid (Android, Windows) | The same in Razor, plus the support and agent screens |

[docs/client.md](../docs/client.md) explains the phone they share.

## Try a call

Start the local phone server:

```bash
cd docker
docker compose up -d
```

Start two phones, for example these two:

```bash
dotnet run --project samples/Tarho.Samples.Avalonia
dotnet run --project samples/Tarho.Samples.BlazorWebAssembly   # http://localhost:5260
```

Sign in to one as `1000` with the password `tarho-dev-1000`, and to the other as `1001` with
`tarho-dev-1001`. Then call `*1001` from the first. With only one phone, call `600` to hear yourself.

`*` and an extension rings that phone directly. An extension without `*` goes through
`Tarho.Samples.WebApi`, which has to be running, see
[docker/README.md](../docker/README.md#numbers-to-call).

## What else each one needs

- The support, agent, department and recording screens call `Tarho.Samples.WebApi`, which also needs
  SQL Server LocalDB, see its own README.
- The console sample needs a real Twilio account.
- The MAUI samples need a MAUI workload, and are built per platform, see their READMEs.
