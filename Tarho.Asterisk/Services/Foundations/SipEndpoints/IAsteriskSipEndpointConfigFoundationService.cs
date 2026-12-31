using Tarho.Abstractions.Models;

namespace Tarho.Asterisk.Services.Foundations.SipEndpoints;

public interface IAsteriskSipEndpointConfigFoundationService
{
    ValueTask AddSipEndpointConfigAsync(SipEndpointConfig config);
    ValueTask RemoveSipEndpointConfigAsync(string extension);
}
