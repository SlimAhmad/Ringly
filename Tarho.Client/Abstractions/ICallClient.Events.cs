using Tarho.Client.Abstractions.Models;

namespace Tarho.Client.Abstractions;

public partial interface ICallClient
{
    IObservable<CallClientEvent> StreamEvents();
}
