using Tarho.Abstractions.Models;
using Tarho.Trunking.Abstractions.Models;

namespace Tarho.Trunking.Asterisk.Services.Orchestrations.MaskedCalls;

public interface IMaskedCallOrchestrationService
{
    ValueTask<CallSession> HandleInboundTrunkCallAsync(TrunkCallEvent trunkEvent);
}
