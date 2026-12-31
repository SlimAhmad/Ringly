using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Ringly.Abstractions;
using Ringly.Abstractions.Models;
using Ringly.Asterisk.Brokers;
using Ringly.Asterisk.Services.Foundations.CallSessions;
using Ringly.Asterisk.Services.Processings.Provisioning;
using Ringly.CallCenter.Abstractions;
using Ringly.CallCenter.Asterisk.Services.Foundations.Queues;

namespace Ringly.CallCenter.Asterisk.Tests.Unit.Registrations;

public class RinglyAsteriskRegistrationTests
{
    [Fact]
    public void ShouldResolveEveryServiceFromOneRegistration()
    {
        // given
        var services = new ServiceCollection();

        // when
        services.AddRinglyAsterisk(SetValidOptions)
            .UseInMemoryStores()
            .AddCallCenter();

        // then
        using ServiceProvider provider = BuildProvider(services);
        using IServiceScope scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<ICallProvider>()
            .Should().BeOfType<AsteriskCallFoundationService>();

        scope.ServiceProvider.GetRequiredService<ICallCenterProvider>()
            .Should().BeOfType<AsteriskCallCenterFoundationService>();

        scope.ServiceProvider.GetRequiredService<ICallProvisioningService>()
            .Should().BeOfType<CallProvisioningService>();
    }

    [Fact]
    public void ShouldReadOptionsFromConfiguration()
    {
        // given
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Asterisk:BaseUrl"] = "http://asterisk.example:8088",
                ["Asterisk:Username"] = "user",
                ["Asterisk:Password"] = "password",
                ["Asterisk:StasisAppName"] = "app",
                ["Asterisk:AmiPort"] = "5039"
            })
            .Build();

        var services = new ServiceCollection();

        // when
        services.AddRinglyAsterisk(configuration.GetSection("Asterisk"));

        // then
        using ServiceProvider provider = services.BuildServiceProvider();
        AsteriskOptions options = provider.GetRequiredService<IOptions<AsteriskOptions>>().Value;

        options.BaseUrl.Should().Be("http://asterisk.example:8088");
        options.AmiPort.Should().Be(5039);
    }

    [Fact]
    public void ShouldNameEverySettingThatIsMissing()
    {
        // given
        var services = new ServiceCollection();
        services.AddRinglyAsterisk(options => { });
        using ServiceProvider provider = services.BuildServiceProvider();

        // when
        Action readOptions = () => _ = provider.GetRequiredService<IOptions<AsteriskOptions>>().Value;

        // then
        readOptions.Should().Throw<OptionsValidationException>()
            .Which.Failures.Should().SatisfyRespectively(
                failure => failure.Should().Contain("BaseUrl"),
                failure => failure.Should().Contain("Username"),
                failure => failure.Should().Contain("Password"),
                failure => failure.Should().Contain("StasisAppName"));
    }

    [Theory]
    [InlineData("localhost:8088")]
    [InlineData("ftp://localhost")]
    [InlineData("/ari")]
    public void ShouldRefuseBaseUrlThatIsNotAWebAddress(string invalidBaseUrl)
    {
        // given
        var services = new ServiceCollection();

        services.AddRinglyAsterisk(options =>
        {
            SetValidOptions(options);
            options.BaseUrl = invalidBaseUrl;
        });

        using ServiceProvider provider = services.BuildServiceProvider();

        // when
        Action readOptions = () => _ = provider.GetRequiredService<IOptions<AsteriskOptions>>().Value;

        // then
        readOptions.Should().Throw<OptionsValidationException>()
            .Which.Failures.Should().ContainSingle(failure => failure.Contains("BaseUrl"));
    }

    [Fact]
    public void ShouldUseOwnStoresWhenGiven()
    {
        // given
        var services = new ServiceCollection();

        // when
        services.AddRinglyAsterisk(SetValidOptions)
            .UseSipCredentialsStore<OwnCredentialsStore>()
            .UseQueueRegistry<OwnQueueRegistry>();

        // then
        using ServiceProvider provider = BuildProvider(services);
        using IServiceScope scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<ISipCredentialsStore>()
            .Should().BeOfType<OwnCredentialsStore>();

        scope.ServiceProvider.GetRequiredService<IQueueRegistry>()
            .Should().BeOfType<OwnQueueRegistry>();
    }

    [Fact]
    public void ShouldKeepServicesThatWereRegisteredByHand()
    {
        // given
        var services = new ServiceCollection();
        services.AddSingleton<ILoggingBroker, OwnLoggingBroker>();

        // when
        services.AddRinglyAsterisk(SetValidOptions);

        // then
        using ServiceProvider provider = services.BuildServiceProvider();

        provider.GetRequiredService<ILoggingBroker>()
            .Should().BeOfType<OwnLoggingBroker>();
    }

    [Fact]
    public async Task ShouldKeepCredentialsInMemoryAsync()
    {
        // given
        var store = new InMemorySipCredentialsStore();
        var credentials = new SipCredentials { ClientId = Guid.NewGuid(), Extension = "1000" };

        // when
        await store.AddAsync(credentials);
        SipCredentials? addedCredentials = await store.RetrieveByClientIdAsync(credentials.ClientId);
        await store.RemoveByClientIdAsync(credentials.ClientId);
        SipCredentials? removedCredentials = await store.RetrieveByClientIdAsync(credentials.ClientId);

        // then
        addedCredentials.Should().BeSameAs(credentials);
        removedCredentials.Should().BeNull();
    }

    [Fact]
    public async Task ShouldKeepQueuesInMemoryAsync()
    {
        // given
        var registry = new InMemoryQueueRegistry();

        var queue = new Ringly.CallCenter.Abstractions.Models.HoldingBridge
        {
            BridgeId = "bridge",
            QueueName = "support"
        };

        // when
        await registry.RegisterAsync(queue);
        var foundQueue = await registry.RetrieveByNameAsync("support");
        var allQueues = await registry.RetrieveAllAsync();
        await registry.RemoveAsync("support");
        var removedQueue = await registry.RetrieveByNameAsync("support");

        // then
        foundQueue.Should().BeSameAs(queue);
        allQueues.Should().Equal(queue);
        removedQueue.Should().BeNull();
    }

    private static void SetValidOptions(AsteriskOptions options)
    {
        options.BaseUrl = "http://localhost:1";
        options.Username = "user";
        options.Password = "password";
        options.StasisAppName = "app";
    }

    private static ServiceProvider BuildProvider(IServiceCollection services) =>
        services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true
        });

    private class OwnCredentialsStore : InMemorySipCredentialsStore;

    private class OwnQueueRegistry : InMemoryQueueRegistry;

    private class OwnLoggingBroker : ILoggingBroker
    {
        public ValueTask LogInformationAsync(string message) => ValueTask.CompletedTask;
        public ValueTask LogTraceAsync(string message) => ValueTask.CompletedTask;
        public ValueTask LogDebugAsync(string message) => ValueTask.CompletedTask;
        public ValueTask LogWarningAsync(string message) => ValueTask.CompletedTask;
        public ValueTask LogErrorAsync(Exception exception) => ValueTask.CompletedTask;
        public ValueTask LogCriticalAsync(Exception exception) => ValueTask.CompletedTask;
    }
}
