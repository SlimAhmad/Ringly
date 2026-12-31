using Tarho.Client.Abstractions.Models;

namespace Tarho.Client.Abstractions;

public partial interface ICallClient
{
    ValueTask RegisterAsync(SipCredentials credentials);

    // Signs out, so that this phone no longer rings.
    ValueTask UnregisterAsync();
}
