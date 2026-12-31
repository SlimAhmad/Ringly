using Xeptions;

namespace Tarho.Trunking.Asterisk.Models.Orchestrations.MaskedCalls.Exceptions;

public class MaskingSessionNotFoundException : Xeption
{
    public MaskingSessionNotFoundException(string dialedNumber)
        : base($"No active masking session found for number: {dialedNumber}")
    { }
}
