using Tarho.Client.Abstractions.Models;
using Tarho.Samples.BlazorHybrid.Models.Support;

namespace Tarho.Samples.BlazorHybrid.Brokers.Apis;

// Liaison between this app and Tarho.Samples.WebApi's ClientsController/SupportController — per
// the-standard-architecture's broker rules, no business logic here, just the HTTP calls
// themselves (provisioning + cold-support routing), matching those controllers' real routes.
public interface ISupportApiBroker
{
    ValueTask<SipCredentials> PostCredentialsAsync(Guid clientId);
    ValueTask<SupportRouteResult> PostSupportRouteAsync(Guid clientId, string queueName);
}
