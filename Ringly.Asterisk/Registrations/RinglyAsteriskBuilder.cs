using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Ringly.Abstractions;
using Ringly.CallCenter.Abstractions;

namespace Ringly.Asterisk.Registrations;

// What AddRinglyAsterisk returns: says where credentials and queues are kept, and is what add-on
// packages such as Ringly.CallCenter.Asterisk extend.
public class RinglyAsteriskBuilder
{
    public RinglyAsteriskBuilder(IServiceCollection services) =>
        this.Services = services;

    public IServiceCollection Services { get; }

    public RinglyAsteriskBuilder UseInMemoryStores()
    {
        this.Services.Replace(
            ServiceDescriptor.Singleton<ISipCredentialsStore, InMemorySipCredentialsStore>());

        this.Services.Replace(
            ServiceDescriptor.Singleton<IQueueRegistry, InMemoryQueueRegistry>());

        return this;
    }

    public RinglyAsteriskBuilder UseSipCredentialsStore<TStore>()
        where TStore : class, ISipCredentialsStore
    {
        this.Services.Replace(ServiceDescriptor.Scoped<ISipCredentialsStore, TStore>());

        return this;
    }

    public RinglyAsteriskBuilder UseQueueRegistry<TRegistry>()
        where TRegistry : class, IQueueRegistry
    {
        this.Services.Replace(ServiceDescriptor.Scoped<IQueueRegistry, TRegistry>());

        return this;
    }
}
