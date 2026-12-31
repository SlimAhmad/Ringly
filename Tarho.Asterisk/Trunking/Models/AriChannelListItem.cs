using Newtonsoft.Json;

namespace Tarho.Trunking.Asterisk.Models;

internal sealed class AriChannelListItem
{
    [JsonProperty("name")]
    public string Name { get; set; } = string.Empty;
}
