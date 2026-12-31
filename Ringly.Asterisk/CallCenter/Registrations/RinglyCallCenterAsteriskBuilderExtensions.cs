using Microsoft.Extensions.DependencyInjection.Extensions;
using Ringly.Asterisk.Registrations;
using Ringly.CallCenter.Abstractions;
using Ringly.CallCenter.Asterisk.Services.Foundations.Queues;

namespace Microsoft.Extensions.DependencyInjection;

public static class RinglyCallCenterAsteriskBuilderExtensions
{
    public static RinglyAsteriskBuilder AddCallCenter(this RinglyAsteriskBuilder builder)
    {
        builder.Services.TryAddScoped<ICallCenterProvider, AsteriskCallCenterFoundationService>();

        return builder;
    }
}
