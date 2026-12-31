using Tarho.Abstractions.Models;

namespace Tarho.Trunking.Asterisk.Brokers;

public partial interface ISipTrunkBroker
{
    ValueTask<Channel> DialOutAsync(string phoneNumber, string trunkName);
}
