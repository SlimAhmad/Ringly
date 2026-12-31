using Xeptions;

namespace Tarho.Asterisk.Models.Foundations.CallSessions.Exceptions;

public class FailedCallProviderServiceException : Xeption
{
    public FailedCallProviderServiceException(Exception innerException)
        : base("Failed call provider service error occurred, contact support.", innerException)
    { }
}
