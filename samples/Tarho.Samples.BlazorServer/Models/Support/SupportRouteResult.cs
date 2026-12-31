namespace Tarho.Samples.BlazorServer.Models.Support;

// Local shape for Tarho.Samples.WebApi's SupportController response (Tarho.Abstractions.Models.
// CallSession) — this app has no project reference to Tarho.Abstractions (a server-side library
// this sample shouldn't depend on directly), so the broker deserializes the same JSON shape into
// this smaller, app-local model instead. Only the field this app's UI actually shows is kept.
public sealed class SupportRouteResult
{
    public string BridgeId { get; set; } = string.Empty;
}
