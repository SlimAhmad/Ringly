using Newtonsoft.Json;

namespace Tarho.Trunking.Asterisk.Models;

internal sealed class AriChannelResponse
{
    [JsonProperty("id")]
    public string Id { get; set; } = string.Empty;
}
