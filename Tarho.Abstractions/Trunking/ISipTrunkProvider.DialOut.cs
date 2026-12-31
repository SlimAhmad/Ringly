using Tarho.Abstractions.Models;

namespace Tarho.Trunking.Abstractions;

public partial interface ISipTrunkProvider
{
    ValueTask<Channel> DialOutAsync(string phoneNumber, string trunkName);
}
