using Xeptions;

namespace Tarho.Asterisk.Models.Processings.Provisioning.Exceptions;

public class InvalidSipCredentialsException : Xeption
{
    public InvalidSipCredentialsException()
        : base("SIP credentials request is invalid.")
    { }
}
