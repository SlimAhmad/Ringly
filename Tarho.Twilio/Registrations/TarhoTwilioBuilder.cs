using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tarho.Abstractions;

namespace Tarho.Twilio.Registrations;

// What AddTarhoTwilio returns: says where credentials are kept, and is what add-on packages such
// as Tarho.CallCenter.Twilio extend.
public class TarhoTwilioBuilder
{
    public TarhoTwilioBuilder(IServiceCollection services) =>
        this.Services = services;

    public IServiceCollection Services { get; }

    public TarhoTwilioBuilder UseInMemoryStores()
    {
        this.Services.Replace(
            ServiceDescriptor.Singleton<ISipCredentialsStore, InMemorySipCredentialsStore>());

        return this;
    }

    public TarhoTwilioBuilder UseSipCredentialsStore<TStore>()
        where TStore : class, ISipCredentialsStore
    {
        this.Services.Replace(ServiceDescriptor.Scoped<ISipCredentialsStore, TStore>());

        return this;
    }
}
