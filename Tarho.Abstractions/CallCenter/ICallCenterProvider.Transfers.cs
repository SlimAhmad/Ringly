using Tarho.Abstractions.Models;

namespace Tarho.CallCenter.Abstractions;

public partial interface ICallCenterProvider
{
    IObservable<ChannelTransferEvent> StreamTransferRequests();
    ValueTask SendTransferProgressAsync(string channelId, TransferState state);
}
