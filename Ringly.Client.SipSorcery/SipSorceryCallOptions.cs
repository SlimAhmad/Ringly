namespace Ringly.Client.SipSorcery;

public class SipSorceryCallOptions
{
    // "wss://calls.example.com/ws" or "ws://..." for SIP over a web socket, or
    // "calls.example.com:5060" for UDP.
    public string RegistrarHost { get; set; } = string.Empty;
    public int RegistrationExpirySeconds { get; set; } = 120;

    // How long signing in may take before it fails.
    public int RegistrationTimeoutSeconds { get; set; } = 15;

    public List<string> IceServerUrls { get; set; } = [];
    public string? IceServerUsername { get; set; }
    public string? IceServerCredential { get; set; }

    // The local address that sound and video use. Left empty, it is the one that reaches the phone
    // server, which keeps calls off adapters the server can't reach: a virtual one such as Docker
    // Desktop's, or a phone's mobile data while the server is on its Wi-Fi.
    public string? BindAddress { get; set; }
}
