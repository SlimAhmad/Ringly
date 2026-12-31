using Xeptions;

namespace Tarho.Asterisk.Models.Foundations.CallSessions.Exceptions;

public class InvalidRouteToQueueRequestException : Xeption
{
    public InvalidRouteToQueueRequestException()
        : base("Route to queue request is invalid.")
    { }
}
