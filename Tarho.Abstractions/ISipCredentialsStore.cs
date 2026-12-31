using Tarho.Abstractions.Models;

namespace Tarho.Abstractions;

// App-level persistence contract — Tarho needs to look up a client's provisioned SIP
// credentials (AddClientCredentialsAsync output) to route a cold support request, but
// does not own where that gets stored. InMemorySipCredentialsStore is there for trying things out.
public interface ISipCredentialsStore
{
    // Nullable, not throwing — matches this codebase's established not-found convention
    // (e.g. IMaskingSessionStore, row #26): the store reports absence, the calling foundation
    // service decides what that means and throws its own domain exception.
    ValueTask<SipCredentials?> RetrieveByClientIdAsync(Guid clientId);

    ValueTask AddAsync(SipCredentials credentials);
    ValueTask RemoveByClientIdAsync(Guid clientId);
}
