namespace Tarho.Samples.BlazorHybrid.Models.Agents;

// Local shape for Tarho.Samples.WebApi's AgentsController claim response
// (Tarho.Abstractions.Models.ClaimResult) — same reasoning as other local stand-ins in this app.
public sealed class ClaimResult
{
    public bool Claimed { get; set; }
    public string ChannelId { get; set; } = string.Empty;
    public string BridgeId { get; set; } = string.Empty;
}
