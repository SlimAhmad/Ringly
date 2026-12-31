using Microsoft.Extensions.DependencyInjection.Extensions;
using Ringly.CallCenter.Abstractions;
using Ringly.CallCenter.Twilio.Services.Foundations.Queues;
using Ringly.Twilio.Brokers;
using Ringly.Twilio.Registrations;

namespace Microsoft.Extensions.DependencyInjection;

public static class RinglyCallCenterTwilioBuilderExtensions
{
    public static RinglyTwilioBuilder AddCallCenter(this RinglyTwilioBuilder builder)
    {
        builder.Services.AddOptions<TwilioOptions>()
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.WorkspaceSid),
                "Ringly: Twilio WorkspaceSid is missing. Queues need a TaskRouter workspace.");

        builder.Services.TryAddScoped<ICallCenterProvider, TwilioCallCenterProvider>();

        return builder;
    }
}
