using Xeptions;

namespace Tarho.Asterisk.Models.Foundations.SipEndpoints.Exceptions;

public class NullSipEndpointConfigException : Xeption
{
    public NullSipEndpointConfigException()
        : base("SIP endpoint config is null.")
    { }
}
