using Microsoft.Extensions.DependencyInjection;

namespace Tarho.Client.Audio;

// Returned by AddTarhoPhone, for what an app may want to change.
public class TarhoPhoneBuilder
{
    public TarhoPhoneBuilder(IServiceCollection services) =>
        this.Services = services;

    public IServiceCollection Services { get; }
}
