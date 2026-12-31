using Newtonsoft.Json;

namespace Tarho.Twilio.Models;

internal sealed class TwilioTaskQueueResponse
{
    [JsonProperty("sid")]
    public string Sid { get; set; } = string.Empty;

    [JsonProperty("friendly_name")]
    public string FriendlyName { get; set; } = string.Empty;
}
