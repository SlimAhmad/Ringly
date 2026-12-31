using Xeptions;

namespace Tarho.AiAgent.Twilio.Models.Exceptions;

public class NullAiAgentConfigException : Xeption
{
    public NullAiAgentConfigException()
        : base("Ai agent config is null.")
    { }
}
