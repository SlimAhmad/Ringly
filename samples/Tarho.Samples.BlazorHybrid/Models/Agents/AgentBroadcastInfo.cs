namespace Tarho.Samples.BlazorHybrid.Models.Agents;

// Local shape for Tarho.Samples.WebApi's AgentsController broadcast stream (Tarho.Abstractions.
// Models.CallBroadcastEvent) — same reasoning as Models/Support/SupportRouteResult.cs: this app
// has no project reference to Tarho.Abstractions, so the broker deserializes the SSE payload
// into this app-local model instead.
public sealed class AgentBroadcastInfo
{
    public string ChannelId { get; set; } = string.Empty;
    public string CallerNumber { get; set; } = string.Empty;
    public string CalledExtension { get; set; } = string.Empty;
}
