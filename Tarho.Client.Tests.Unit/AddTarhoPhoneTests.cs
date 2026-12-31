using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Tarho.Client.SipSorcery;

namespace Tarho.Client.Tests.Unit;

public class AddTarhoPhoneTests
{
    [Fact]
    public async Task ShouldCreateAPhoneFromOneLineAsync()
    {
        // given
        var services = new ServiceCollection();

        // when
        services.AddTarhoPhone(options => options.Server = "wss://calls.example.com/ws");
        await using ServiceProvider provider = services.BuildServiceProvider(validateScopes: true);
        var phone = provider.GetRequiredService<ITarhoPhone>();

        // then
        phone.State.Should().Be(PhoneState.SignedOut);
        phone.HasLoudspeaker.Should().BeFalse();

        provider.GetRequiredService<IOptions<SipSorceryCallOptions>>().Value.RegistrarHost
            .Should().Be("wss://calls.example.com/ws");
    }

    [Fact]
    public void ShouldSayWhichSettingIsMissing()
    {
        // given
        var services = new ServiceCollection();
        services.AddTarhoPhone(_ => { });
        using ServiceProvider provider = services.BuildServiceProvider();

        // when
        Action createPhone = () => provider.GetRequiredService<ITarhoPhone>();

        // then
        createPhone.Should().Throw<OptionsValidationException>().WithMessage("*Server*");
    }
}
