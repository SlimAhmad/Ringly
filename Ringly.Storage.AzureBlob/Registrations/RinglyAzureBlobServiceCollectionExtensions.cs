using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Ringly.Storage.Abstractions;
using Ringly.Storage.AzureBlob.Brokers;
using Ringly.Storage.AzureBlob.Services.Foundations.RecordingStorage;

namespace Microsoft.Extensions.DependencyInjection;

public static class RinglyAzureBlobServiceCollectionExtensions
{
    public static IServiceCollection AddRinglyAzureBlobStorage(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<AzureBlobOptions>(configuration);

        return AddRinglyAzureBlobStorageServices(services);
    }

    public static IServiceCollection AddRinglyAzureBlobStorage(
        this IServiceCollection services,
        Action<AzureBlobOptions> configureOptions)
    {
        services.Configure(configureOptions);

        return AddRinglyAzureBlobStorageServices(services);
    }

    private static IServiceCollection AddRinglyAzureBlobStorageServices(IServiceCollection services)
    {
        services.AddOptions<AzureBlobOptions>()
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.ConnectionString),
                "Ringly: Azure Blob Storage ConnectionString is missing.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.ContainerName),
                "Ringly: Azure Blob Storage ContainerName is missing.")
            .ValidateOnStart();

        services.AddLogging();
        services.TryAddSingleton<ILoggingBroker, LoggingBroker>();
        services.TryAddSingleton<IAzureBlobBroker, AzureBlobBroker>();
        services.TryAddSingleton<IRecordingStorageProvider, AzureBlobRecordingStorageProvider>();

        return services;
    }
}
