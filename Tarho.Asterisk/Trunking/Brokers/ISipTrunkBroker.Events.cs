using Tarho.Trunking.Abstractions.Models;

namespace Tarho.Trunking.Asterisk.Brokers;

public partial interface ISipTrunkBroker
{
    IObservable<TrunkCallEvent> StreamInboundTrunkCallsAsync();
}
