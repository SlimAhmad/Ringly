using Xeptions;

namespace Tarho.CallCenter.Asterisk.Models.Foundations.Agents.Exceptions;

public class AgentDependencyException : Xeption
{
    public AgentDependencyException(Xeption innerException)
        : base("Agent dependency error occurred, contact support.", innerException)
    { }
}
