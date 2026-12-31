namespace Ringly.Client;

public class RinglyPhoneOptions
{
    // Where the phone server listens: "wss://calls.example.com/ws" for SIP over a web socket, which
    // is what browsers need and what passes most firewalls, or "calls.example.com:5060" for UDP.
    public string Server { get; set; } = string.Empty;

    // STUN and TURN servers, such as "turn:calls.example.com:3478". Phones outside the server's own
    // network usually need one before sound gets through.
    public List<string> IceServerUrls { get; set; } = [];
    public string? IceServerUsername { get; set; }
    public string? IceServerCredential { get; set; }

    // Rings on an incoming call, and plays the ringing tone while calling.
    public bool PlayRingtones { get; set; } = true;
}
