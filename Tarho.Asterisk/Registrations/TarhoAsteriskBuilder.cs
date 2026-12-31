using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tarho.Abstractions;
using Tarho.CallCenter.Abstractions;

namespace Tarho.Asterisk.Registrations;

// What AddTarhoAsterisk returns: says where credentials and queues are kept, and is what add-on
// packages such as Tarho.CallCenter.Asterisk extend.
public class TarhoAsteriskBuilder
{
    public TarhoAsteriskBuilder(IServiceCollection services) =>
        this.Services = services;

    public IServiceCollection Services { get; }

    public TarhoAsteriskBuilder UseInMemoryStores()
    {
        this.Services.Replace(
            ServiceDescriptor.Singleton<ISipCredentialsStore, InMemorySipCredentialsStore>());

        this.Services.Replace(
            ServiceDescriptor.Singleton<IQueueRegistry, InMemoryQueueRegistry>());

        return this;
    }

    public TarhoAsteriskBuilder UseSipCredentialsStore<TStore>()
        where TStore : class, ISipCredentialsStore
    {
        this.Services.Replace(ServiceDescriptor.Scoped<ISipCredentialsStore, TStore>());

        return this;
    }

    public TarhoAsteriskBuilder UseQueueRegistry<TRegistry>()
        where TRegistry : class, IQueueRegistry
    {
        this.Services.Replace(ServiceDescriptor.Scoped<IQueueRegistry, TRegistry>());

        return this;
    }
}
