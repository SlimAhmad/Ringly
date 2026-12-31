using Tarho.Abstractions.Models;

namespace Tarho.Asterisk.Services.Orchestrations.Onboarding;

public interface IUserOnboardingOrchestrationService
{
    ValueTask<SipCredentials> OnboardClientForCallingAsync(Guid clientId);
}
