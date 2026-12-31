using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Ringly.Abstractions;

namespace Ringly.Twilio.Registrations;

// What AddRinglyTwilio returns: says where credentials are kept, and is what add-on packages such
// as Ringly.CallCenter.Twilio extend.
public class RinglyTwilioBuilder
{
    public RinglyTwilioBuilder(IServiceCollection services) =>
        this.Services = services;

    public IServiceCollection Services { get; }

    public RinglyTwilioBuilder UseInMemoryStores()
    {
        this.Services.Replace(
            ServiceDescriptor.Singleton<ISipCredentialsStore, InMemorySipCredentialsStore>());

        return this;
    }

    public RinglyTwilioBuilder UseSipCredentialsStore<TStore>()
        where TStore : class, ISipCredentialsStore
    {
        this.Services.Replace(ServiceDescriptor.Scoped<ISipCredentialsStore, TStore>());

        return this;
    }
}
