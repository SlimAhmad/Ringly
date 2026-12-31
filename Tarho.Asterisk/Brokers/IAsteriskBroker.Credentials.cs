using Tarho.Abstractions.Models;
using Tarho.Asterisk.Models;

namespace Tarho.Asterisk.Brokers;

public partial interface IAsteriskBroker
{
    ValueTask<IReadOnlyList<ConfigTuple>> RetrieveSipEndpointConfigAsync(string extension);
    ValueTask InsertSipEndpointConfigAsync(SipEndpointConfig config);
    ValueTask RemoveSipEndpointConfigObjectAsync(string objectType, string extension);
}
