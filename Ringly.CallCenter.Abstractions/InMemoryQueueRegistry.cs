using System.Collections.Concurrent;
using Ringly.CallCenter.Abstractions.Models;

namespace Ringly.CallCenter.Abstractions;

// Keeps queues in memory, so they are gone after a restart. Meant for trying Ringly out and for
// tests: register your own IQueueRegistry, backed by a database, for anything else.
public class InMemoryQueueRegistry : IQueueRegistry
{
    private readonly ConcurrentDictionary<string, HoldingBridge> queues = new();

    public ValueTask<HoldingBridge?> RetrieveByNameAsync(string queueName) =>
        ValueTask.FromResult(this.queues.GetValueOrDefault(queueName));

    public ValueTask RegisterAsync(HoldingBridge holdingBridge)
    {
        this.queues[holdingBridge.QueueName] = holdingBridge;

        return ValueTask.CompletedTask;
    }

    public ValueTask<IReadOnlyList<HoldingBridge>> RetrieveAllAsync() =>
        ValueTask.FromResult<IReadOnlyList<HoldingBridge>>([.. this.queues.Values]);

    public ValueTask RemoveAsync(string queueName)
    {
        this.queues.TryRemove(queueName, out _);

        return ValueTask.CompletedTask;
    }
}
