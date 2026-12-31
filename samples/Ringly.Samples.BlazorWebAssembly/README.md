# Ringly.Samples.BlazorWebAssembly

A phone that runs entirely in the browser: sign in, voice and video calls, answer, mute, keys and
hang up.

```bash
cd docker && docker compose up -d && cd ..
dotnet run --project samples/Ringly.Samples.BlazorWebAssembly
```

Open `http://localhost:5260` and sign in as `1000` with the password `ringly-dev-1000`. Call `600` to
hear yourself, or open a second tab as `1001` (`ringly-dev-1001`) and call `*1001` from the first.

The setup is one line in `Program.cs`, and `App.razor` is the whole screen. See
[docs/client.md](../../docs/client.md).

Away from `localhost` the page needs `https`, and then the phone server needs `wss://` with a
certificate that browsers trust.
