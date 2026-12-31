using Tarho.Trunking.Abstractions.Models;

namespace Tarho.Trunking.Abstractions;

public partial interface ISipTrunkProvider
{
    ValueTask ConfigureTrunkAsync(SipTrunkConfig config);
    ValueTask RemoveTrunkAsync(string trunkName);
}
