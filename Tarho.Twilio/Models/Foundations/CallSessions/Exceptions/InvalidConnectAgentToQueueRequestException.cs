using Xeptions;

namespace Tarho.Twilio.Models.Foundations.CallSessions.Exceptions;

public class InvalidConnectAgentToQueueRequestException : Xeption
{
    public InvalidConnectAgentToQueueRequestException()
        : base("Connect agent to queue request is invalid.")
    { }
}
