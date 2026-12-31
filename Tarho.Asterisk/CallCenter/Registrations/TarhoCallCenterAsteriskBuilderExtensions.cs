using Microsoft.Extensions.DependencyInjection.Extensions;
using Tarho.Asterisk.Registrations;
using Tarho.CallCenter.Abstractions;
using Tarho.CallCenter.Asterisk.Services.Foundations.Queues;

namespace Microsoft.Extensions.DependencyInjection;

public static class TarhoCallCenterAsteriskBuilderExtensions
{
    public static TarhoAsteriskBuilder AddCallCenter(this TarhoAsteriskBuilder builder)
    {
        builder.Services.TryAddScoped<ICallCenterProvider, AsteriskCallCenterFoundationService>();

        return builder;
    }
}
