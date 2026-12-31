using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tarho.Storage.Abstractions;
using Tarho.Storage.AzureBlob.Brokers;
using Tarho.Storage.AzureBlob.Services.Foundations.RecordingStorage;

namespace Microsoft.Extensions.DependencyInjection;

public static class TarhoAzureBlobServiceCollectionExtensions
{
    public static IServiceCollection AddTarhoAzureBlobStorage(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<AzureBlobOptions>(configuration);

        return AddTarhoAzureBlobStorageServices(services);
    }

    public static IServiceCollection AddTarhoAzureBlobStorage(
        this IServiceCollection services,
        Action<AzureBlobOptions> configureOptions)
    {
        services.Configure(configureOptions);

        return AddTarhoAzureBlobStorageServices(services);
    }

    private static IServiceCollection AddTarhoAzureBlobStorageServices(IServiceCollection services)
    {
        services.AddOptions<AzureBlobOptions>()
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.ConnectionString),
                "Tarho: Azure Blob Storage ConnectionString is missing.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.ContainerName),
                "Tarho: Azure Blob Storage ContainerName is missing.")
            .ValidateOnStart();

        services.AddLogging();
        services.TryAddSingleton<ILoggingBroker, LoggingBroker>();
        services.TryAddSingleton<IAzureBlobBroker, AzureBlobBroker>();
        services.TryAddSingleton<IRecordingStorageProvider, AzureBlobRecordingStorageProvider>();

        return services;
    }
}
