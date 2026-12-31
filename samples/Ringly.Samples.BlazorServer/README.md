# Ringly.Samples.BlazorServer

A Blazor Server app with a phone in the visitor's browser: voice and video calls, a "Request support"
flow, an agent console, departments and recordings. It runs on Windows, macOS and Linux.

`Program.cs` sets the phone up in one call, `AddRinglyPhone(...)`, from the `RinglyPhone` section of
`appsettings.json`. The call itself runs in the browser, so no sound passes through this app. See
[docs/client.md](../../docs/client.md).

Each feature is its own view service and component under `Components/Cores/`, on one page,
`Home.razor`.

## Run it

```bash
cd docker && docker compose up -d && cd ..
dotnet run --project samples/Ringly.Samples.BlazorServer
```

Open `http://localhost:5250`. `RinglyPhone:Server` is the phone server's address as the browser reaches
it, so change `localhost` there if the browser is on another computer. Browsers then also want `https`.

Support, the agent console, departments and recordings need `Ringly.Samples.WebApi` running, at
`WebApiClient:BaseUrl`. Calls work without it.

## Styling

Tailwind CSS v4. After editing any `.razor` markup, regenerate `wwwroot/app.css`:

```bash
npm install        # first time only
npm run build:css  # one-shot
npm run watch:css   # watches for changes while developing
```

## Walkthrough

1. **Sign in** as `1000` with the password `ringly-dev-1000`.
2. **Call** `600` to hear yourself. Or open a second tab as `1001` (`ringly-dev-1001`), and call
   `*1001` from the first with **Audio call** or **Video call**.
3. **Support**: enter a queue name and tap **Request support** — this
   provisions a fresh identity via `Ringly.Samples.WebApi`'s
   `ClientsController`, signs this page's phone in with it, then
   routes it into the named queue via `SupportController`. This originates a
   real call *to this app's own newly-registered identity* — **you must
   answer it** like any other incoming call before you're actually placed on
   hold in the queue.
4. **Agent console**: register a second instance of this app (or another
   sample) under a known SIP extension via step 1 first —
   e.g. `1001`. Then, in the Agent Console, set **"Agent app name" to that
   exact same extension** and toggle **Available**. Nothing in this UI states
   it, but `agentAppName` IS treated as the agent's own SIP extension: claiming
   originates a real call to it. Watch the "Incoming calls" list — customers
   routed into a queue via step 3 appear here in real time, with a **Claim**
   button per entry. Claiming rings a new incoming call on the agent's own
   registered device (the same one from step 1) — answer it
   to actually talk to the customer. Full details:
   [WebApi README](../Ringly.Samples.WebApi/README.md#customer-support-walkthrough).
5. **Departments**: register/list/remove queues from the UI instead of a raw
   `curl` call — the same queue names step 3's "Request support" flow uses.
6. **Recordings**: once you've claimed a call in step 4, this panel shows the
   active bridge automatically (no bridge ID to type) — start a recording, stop
   it, and it uploads to blob storage (Azurite locally by default; see the
   WebApi README's own Recordings section). Requires `docker compose up -d
   azurite` running alongside the rest of the stack.
