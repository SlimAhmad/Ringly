using Tarho.Trunking.Abstractions.Models;

namespace Tarho.Trunking.Abstractions;

public partial interface ISipTrunkProvider
{
    IObservable<TrunkCallEvent> StreamInboundTrunkCallsAsync();
}
