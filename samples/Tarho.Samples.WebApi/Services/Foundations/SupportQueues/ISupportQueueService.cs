using Tarho.Samples.WebApi.Models.Foundations.SupportQueues;

namespace Tarho.Samples.WebApi.Services.Foundations.SupportQueues;

public interface ISupportQueueService
{
    ValueTask<SupportQueue> AddSupportQueueAsync(SupportQueue supportQueue);
    ValueTask<IQueryable<SupportQueue>> RetrieveAllSupportQueuesAsync();
    ValueTask<SupportQueue> RetrieveSupportQueueByIdAsync(Guid supportQueueId);
    ValueTask<SupportQueue?> RetrieveSupportQueueByNameAsync(string queueName);
    ValueTask<SupportQueue> ModifySupportQueueAsync(SupportQueue supportQueue);
    ValueTask<SupportQueue> RemoveSupportQueueByIdAsync(Guid supportQueueId);
}
