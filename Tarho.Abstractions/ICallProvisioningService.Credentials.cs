using Tarho.Abstractions.Models;

namespace Tarho.Abstractions;

public partial interface ICallProvisioningService
{
    ValueTask<SipCredentials> AddClientCredentialsAsync(Guid clientId);
    ValueTask RemoveClientCredentialsAsync(string extension);
}
