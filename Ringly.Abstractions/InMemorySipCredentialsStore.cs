using System.Collections.Concurrent;
using Ringly.Abstractions.Models;

namespace Ringly.Abstractions;

// Keeps credentials in memory, so they are gone after a restart. Meant for trying Ringly out and
// for tests: register your own ISipCredentialsStore, backed by a database, for anything else.
public class InMemorySipCredentialsStore : ISipCredentialsStore
{
    private readonly ConcurrentDictionary<Guid, SipCredentials> credentials = new();

    public ValueTask<SipCredentials?> RetrieveByClientIdAsync(Guid clientId) =>
        ValueTask.FromResult(this.credentials.GetValueOrDefault(clientId));

    public ValueTask AddAsync(SipCredentials credentials)
    {
        this.credentials[credentials.ClientId] = credentials;

        return ValueTask.CompletedTask;
    }

    public ValueTask RemoveByClientIdAsync(Guid clientId)
    {
        this.credentials.TryRemove(clientId, out _);

        return ValueTask.CompletedTask;
    }
}
