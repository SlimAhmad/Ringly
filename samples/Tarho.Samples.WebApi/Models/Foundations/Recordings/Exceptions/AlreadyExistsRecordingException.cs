using Xeptions;

namespace Tarho.Samples.WebApi.Models.Foundations.Recordings.Exceptions;

public class AlreadyExistsRecordingException : Xeption
{
    public AlreadyExistsRecordingException(Exception innerException)
        : base("Recording already exists.", innerException)
    { }
}
