using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Tarho.Storage.Abstractions;
using Tarho.Storage.AzureBlob.Brokers;
using Tarho.Storage.AzureBlob.Services.Foundations.RecordingStorage;

namespace Tarho.Storage.AzureBlob.Tests.Unit.Registrations;

public class TarhoAzureBlobRegistrationTests
{
    [Fact]
    public void ShouldResolveTheRecordingStorageFromOneRegistration()
    {
        // given
        var services = new ServiceCollection();

        // when
        services.AddTarhoAzureBlobStorage(options =>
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
        services.AddTarhoAzureBlobStorage(options => { });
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
