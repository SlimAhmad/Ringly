using Tarho.CallCenter.Abstractions.Models;

namespace Tarho.CallCenter.Abstractions;

public partial interface ICallCenterProvider
{
    ValueTask<HoldingBridge> CreateQueueAsync(QueueConfig config);
}
