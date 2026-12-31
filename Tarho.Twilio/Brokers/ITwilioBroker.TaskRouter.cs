using Tarho.Twilio.Models;

namespace Tarho.Twilio.Brokers;

public partial interface ITwilioBroker
{
    ValueTask<TwilioTaskQueue> InsertTaskQueueAsync(string friendlyName);
}
