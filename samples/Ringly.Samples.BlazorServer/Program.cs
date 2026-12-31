using Ringly.Samples.BlazorServer.Brokers.Apis;
using Ringly.Samples.BlazorServer.Components;
using Ringly.Samples.BlazorServer.ViewServices.Agents;
using Ringly.Samples.BlazorServer.ViewServices.Departments;
using Ringly.Samples.BlazorServer.ViewServices.Recordings;
using Ringly.Samples.BlazorServer.ViewServices.Support;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddControllers();

// The whole phone: signing in, calls, microphone, speaker, camera, echo cancelling and ringtones.
// It runs in each visitor's browser, so Server is an address that the browser can reach.
builder.Services.AddRinglyPhone(options =>
    builder.Configuration.GetSection("RinglyPhone").Bind(options));

// Scoped, like the phone: every visitor has their own.
builder.Services.AddScoped<ISupportViewService, SupportViewService>();
builder.Services.AddScoped<IDepartmentsViewService, DepartmentsViewService>();
builder.Services.AddScoped<IRecordingViewService, RecordingViewService>();
builder.Services.AddScoped<IAgentConsoleViewService, AgentConsoleViewService>();

// These call Ringly.Samples.WebApi.
builder.Services.AddSingleton<ISupportApiBroker, SupportApiBroker>();
builder.Services.AddSingleton<IQueueApiBroker, QueueApiBroker>();
builder.Services.AddSingleton<IRecordingApiBroker, RecordingApiBroker>();
builder.Services.AddSingleton<IAgentConsoleApiBroker, AgentConsoleApiBroker>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapControllers();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
