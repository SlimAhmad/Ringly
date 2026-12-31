namespace Ringly.Client;

public interface IRingtonePlayer
{
    // The phone itself ringing.
    ValueTask PlayIncomingAsync();

    // What a caller hears while the other phone rings.
    ValueTask PlayOutgoingAsync();

    ValueTask StopAsync();
}
