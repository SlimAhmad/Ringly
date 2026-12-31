using Microsoft.Extensions.DependencyInjection;

namespace Ringly.Client.Audio;

// Returned by AddRinglyPhone, for what an app may want to change.
public class RinglyPhoneBuilder
{
    public RinglyPhoneBuilder(IServiceCollection services) =>
        this.Services = services;

    public IServiceCollection Services { get; }
}
