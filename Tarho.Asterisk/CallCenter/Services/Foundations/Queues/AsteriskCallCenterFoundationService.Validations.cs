using Tarho.CallCenter.Abstractions.Models;
using Tarho.CallCenter.Asterisk.Models.Foundations.Queues.Exceptions;

namespace Tarho.CallCenter.Asterisk.Services.Foundations.Queues;

public partial class AsteriskCallCenterFoundationService
{
    private static void ValidateQueueConfig(QueueConfig config)
    {
        if (config is null)
        {
            throw new NullQueueConfigException();
        }

        var invalidQueueConfigException = new InvalidQueueConfigException();

        if (string.IsNullOrWhiteSpace(config.Name))
        {
            invalidQueueConfigException.UpsertDataList(
                key: nameof(QueueConfig.Name),
                value: "Value is required");
        }

        invalidQueueConfigException.ThrowIfContainsErrors();
    }
}
