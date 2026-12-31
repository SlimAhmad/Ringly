using Xeptions;

namespace Tarho.Asterisk.Models.Foundations.SipEndpoints.Exceptions;

public class ExtensionNotFoundException : Xeption
{
    public ExtensionNotFoundException(Exception innerException)
        : base("Extension not found.", innerException)
    { }
}
