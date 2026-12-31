using Xeptions;

namespace Tarho.CallCenter.Asterisk.Models.Foundations.Recordings.Exceptions;

public class InvalidRecordingRequestException : Xeption
{
    public InvalidRecordingRequestException()
        : base("Recording request is invalid.")
    { }
}
