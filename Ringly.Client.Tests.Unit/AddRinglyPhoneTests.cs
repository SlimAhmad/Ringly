using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Ringly.Client.SipSorcery;

namespace Ringly.Client.Tests.Unit;

public class AddRinglyPhoneTests
{
    [Fact]
    public async Task ShouldCreateAPhoneFromOneLineAsync()
    {
        // given
        var services = new ServiceCollection();

        // when
        services.AddRinglyPhone(options => options.Server = "wss://calls.example.com/ws");
        await using ServiceProvider provider = services.BuildServiceProvider(validateScopes: true);
        var phone = provider.GetRequiredService<IRinglyPhone>();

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
        services.AddRinglyPhone(_ => { });
        using ServiceProvider provider = services.BuildServiceProvider();

        // when
        Action createPhone = () => provider.GetRequiredService<IRinglyPhone>();

        // then
        createPhone.Should().Throw<OptionsValidationException>().WithMessage("*Server*");
    }
}
