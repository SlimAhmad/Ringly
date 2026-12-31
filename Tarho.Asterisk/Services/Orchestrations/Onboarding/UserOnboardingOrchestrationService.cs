using Tarho.Abstractions;
using Tarho.Abstractions.Models;
using Tarho.Asterisk.Brokers;

namespace Tarho.Asterisk.Services.Orchestrations.Onboarding;

public partial class UserOnboardingOrchestrationService : IUserOnboardingOrchestrationService
{
    private readonly ICallProvisioningService callProvisioningService;
    private readonly ILoggingBroker loggingBroker;

    public UserOnboardingOrchestrationService(
        ICallProvisioningService callProvisioningService,
        ILoggingBroker loggingBroker)
    {
        this.callProvisioningService = callProvisioningService;
        this.loggingBroker = loggingBroker;
    }

    public ValueTask<SipCredentials> OnboardClientForCallingAsync(Guid clientId) =>
    TryCatch(async () =>
        await this.callProvisioningService.AddClientCredentialsAsync(clientId));
}
