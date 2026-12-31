using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Ringly.Samples.BlazorWebAssembly;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");

// The whole phone: signing in, calls, microphone, speaker, camera, echo cancelling and ringtones.
builder.Services.AddRinglyPhone(options =>
    options.Server = "ws://localhost:8088/ws");

await builder.Build().RunAsync();
