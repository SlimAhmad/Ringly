namespace Ringly.Client.Abstractions.Models;

// The values CallClientEvent.EventType can have. "Dtmf" is followed by the key: "Dtmf:5".
public static class CallClientEventTypes
{
    public const string Registered = "Registered";
    public const string RegistrationLost = "RegistrationLost";
    public const string CallPlaced = "CallPlaced";
    public const string IncomingCall = "IncomingCall";
    public const string CallAnswered = "CallAnswered";
    public const string CallHungup = "CallHungup";
    public const string CallFailed = "CallFailed";

    // The call goes on, but the microphone or speaker doesn't work.
    public const string SoundFailed = "SoundFailed";
    public const string DtmfPrefix = "Dtmf:";
}
