using Microsoft.Extensions.DependencyInjection.Extensions;
using Tarho.CallCenter.Abstractions;
using Tarho.CallCenter.Twilio.Services.Foundations.Queues;
using Tarho.Twilio.Brokers;
using Tarho.Twilio.Registrations;

namespace Microsoft.Extensions.DependencyInjection;

public static class TarhoCallCenterTwilioBuilderExtensions
{
    public static TarhoTwilioBuilder AddCallCenter(this TarhoTwilioBuilder builder)
    {
        builder.Services.AddOptions<TwilioOptions>()
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.WorkspaceSid),
                "Tarho: Twilio WorkspaceSid is missing. Queues need a TaskRouter workspace.");

        builder.Services.TryAddScoped<ICallCenterProvider, TwilioCallCenterProvider>();

        return builder;
    }
}
