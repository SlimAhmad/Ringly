using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Tarho.Trunking.Asterisk.Brokers;
using Tarho.Trunking.Asterisk.Services.Foundations.Trunks;
using Tarho.Trunking.Asterisk.Services.Monitoring.SpendAlerts;

namespace Tarho.Trunking.Asterisk.Tests.Unit.Registrations;

public class TarhoTrunkingRegistrationTests
{
    [Fact]
    public void ShouldResolveEveryServiceFromOneRegistration()
    {
        // given
        var services = new ServiceCollection();

        // when
        services.AddTarhoTrunking(options =>
        {
            options.BaseUrl = "http://localhost:1";
            options.Username = "user";
            options.Password = "password";
            options.StasisAppName = "app";
        })
        .AddTarhoTrunkSpendAlerts();

        // then
        using ServiceProvider provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

        using IServiceScope scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<ISipTrunkFoundationService>()
            .Should().BeOfType<SipTrunkFoundationService>();

        provider.GetServices<IHostedService>()
            .Should().ContainSingle(service => service is TrunkSpendAlertBackgroundService);
    }

    [Fact]
    public void ShouldNameEverySettingThatIsMissing()
    {
        // given
        var services = new ServiceCollection();
        services.AddTarhoTrunking(options => { });
        using ServiceProvider provider = services.BuildServiceProvider();

        // when
        Action readOptions = () => _ = provider.GetRequiredService<IOptions<SipTrunkOptions>>().Value;

        // then
        readOptions.Should().Throw<OptionsValidationException>()
            .Which.Failures.Should().HaveCount(4);
    }
}
