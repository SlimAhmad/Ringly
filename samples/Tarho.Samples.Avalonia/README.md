# Tarho.Samples.Avalonia

A desktop phone for Windows, macOS and Linux in one window: sign in, call, answer, mute, keys and
hang up.

```bash
cd docker && docker compose up -d && cd ..
dotnet run --project samples/Tarho.Samples.Avalonia
```

Sign in as `1000` with the password `tarho-dev-1000`, and call `600` to hear yourself. Start the app a
second time as `1001` (`tarho-dev-1001`) and call `*1001` from the first to talk between the two.

To use another phone server:

```bash
dotnet run --project samples/Tarho.Samples.Avalonia -- wss://calls.example.com/ws
```

The setup is one line in `App.axaml.cs`. `MainWindow.axaml` binds to `ITarhoPhone` directly. See
[docs/client.md](../../docs/client.md).

Tried on Linux against the phone server in `docker/`. Windows and macOS haven't been tried yet.
