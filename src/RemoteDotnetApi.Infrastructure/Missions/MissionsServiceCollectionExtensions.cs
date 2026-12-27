using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RemoteDotnetApi.Core.Missions;

namespace RemoteDotnetApi.Infrastructure.Missions;

public static class MissionsServiceCollectionExtensions
{
    /// <summary>Adds the sources, the storage and the collection, shared by the API and the collector.</summary>
    public static IServiceCollection AddMissions(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);

        services.Configure<StorageOptions>(configuration.GetSection("Storage"));
        services.Configure<HimalayasOptions>(configuration.GetSection("Sources:Himalayas"));
        services.Configure<FranceTravailOptions>(configuration.GetSection("Sources:FranceTravail"));
        services.Configure<AdzunaOptions>(configuration.GetSection("Sources:Adzuna"));

        services.AddSource<HimalayasSource>("https://himalayas.app/");
        services.AddSource<FranceTravailSource>("https://api.francetravail.io/");
        services.AddSource<AdzunaSource>("https://api.adzuna.com/");

        services.AddSingleton<IJobStore, JobStore>();
        services.AddSingleton<JobSynchronizer>();
        return services;
    }

    private static void AddSource<TSource>(this IServiceCollection services, string baseAddress)
        where TSource : class, IJobSource
    {
        // The timeouts are managed by the resilience handler, which also retries the transient errors
        // and waits for the Retry-After delay on a 429
        services
            .AddHttpClient(typeof(TSource).Name, client =>
            {
                client.BaseAddress = new Uri(baseAddress);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("job-collector/1.0");
                client.Timeout = Timeout.InfiniteTimeSpan;
            })
            .AddStandardResilienceHandler(options => options.TotalRequestTimeout.Timeout = TimeSpan.FromMinutes(3));

        services.AddSingleton<IJobSource>(provider => ActivatorUtilities.CreateInstance<TSource>(
            provider,
            provider.GetRequiredService<IHttpClientFactory>().CreateClient(typeof(TSource).Name)));
    }
}
