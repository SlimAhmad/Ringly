using Tarho.Abstractions.Models;

namespace Tarho.Asterisk.Brokers;

public partial interface IAsteriskBroker
{
    IObservable<ChannelTransferEvent> StreamTransferRequests();
    ValueTask SendTransferProgressAsync(string channelId, TransferState state);
}
