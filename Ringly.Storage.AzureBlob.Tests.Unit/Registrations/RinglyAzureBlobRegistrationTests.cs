using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Ringly.Storage.Abstractions;
using Ringly.Storage.AzureBlob.Brokers;
using Ringly.Storage.AzureBlob.Services.Foundations.RecordingStorage;

namespace Ringly.Storage.AzureBlob.Tests.Unit.Registrations;

public class RinglyAzureBlobRegistrationTests
{
    [Fact]
    public void ShouldResolveTheRecordingStorageFromOneRegistration()
    {
        // given
        var services = new ServiceCollection();

        // when
        services.AddRinglyAzureBlobStorage(options =>
        {
            options.ConnectionString = "UseDevelopmentStorage=true";
            options.ContainerName = "recordings";
        });

        // then
        using ServiceProvider provider = services.BuildServiceProvider(validateScopes: true);

        provider.GetRequiredService<IRecordingStorageProvider>()
            .Should().BeOfType<AzureBlobRecordingStorageProvider>();
    }

    [Fact]
    public void ShouldNameEverySettingThatIsMissing()
    {
        // given
        var services = new ServiceCollection();
        services.AddRinglyAzureBlobStorage(options => { });
        using ServiceProvider provider = services.BuildServiceProvider();

        // when
        Action readOptions = () => _ = provider.GetRequiredService<IOptions<AzureBlobOptions>>().Value;

        // then
        readOptions.Should().Throw<OptionsValidationException>()
            .Which.Failures.Should().SatisfyRespectively(
                failure => failure.Should().Contain("ConnectionString"),
                failure => failure.Should().Contain("ContainerName"));
    }
}
