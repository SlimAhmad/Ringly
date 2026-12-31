using Tarho.Abstractions.Models;

namespace Tarho.Trunking.Asterisk.Services.Foundations.Trunks;

public interface ISipTrunkFoundationService
{
    ValueTask<Channel> DialOutAsync(string phoneNumber, string trunkName);
}
