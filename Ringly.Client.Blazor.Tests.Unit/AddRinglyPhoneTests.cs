using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;

namespace Ringly.Client.Blazor.Tests.Unit;

public class AddRinglyPhoneTests
{
    [Fact]
    public async Task ShouldGiveEveryPageItsOwnPhoneAsync()
    {
        // given
        await using ServiceProvider provider = CreateProvider("wss://calls.example.com/ws");
        await using AsyncServiceScope firstPage = provider.CreateAsyncScope();
        await using AsyncServiceScope secondPage = provider.CreateAsyncScope();

        // when
        var firstPhone = firstPage.ServiceProvider.GetRequiredService<IRinglyPhone>();
        var samePhone = firstPage.ServiceProvider.GetRequiredService<IRinglyPhone>();
        var secondPhone = secondPage.ServiceProvider.GetRequiredService<IRinglyPhone>();

        // then
        samePhone.Should().BeSameAs(firstPhone);
        secondPhone.Should().NotBeSameAs(firstPhone);
        firstPhone.IsSignedOut.Should().BeTrue();
        firstPhone.HasLoudspeaker.Should().BeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("calls.example.com:5060")]
    [InlineData("https://calls.example.com")]
    public async Task ShouldExplainAServerThatABrowserCannotReachAsync(string server)
    {
        // given
        await using ServiceProvider provider = CreateProvider(server);
        await using AsyncServiceScope page = provider.CreateAsyncScope();

        // when
        Action getPhone = () => page.ServiceProvider.GetRequiredService<IRinglyPhone>();

        // then
        getPhone.Should().Throw<OptionsValidationException>().WithMessage("*web socket*");
    }

    private static ServiceProvider CreateProvider(string server)
    {
        var services = new ServiceCollection();
        services.AddScoped<IJSRuntime>(_ => new PretendBrowser());
        services.AddRinglyPhone(options => options.Server = server);

        return services.BuildServiceProvider(validateScopes: true);
    }
}
