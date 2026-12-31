using Tarho.Abstractions.Models;

namespace Tarho.Asterisk.Brokers;

public partial interface IAsteriskBroker
{
    IObservable<CallCenterEvent> StreamCallCenterEvents();
}
