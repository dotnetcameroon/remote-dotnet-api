using RemoteDotnetApi.Domain;
using RemoteDotnetApi.Sources;
using RemoteDotnetApi.Storage;

namespace RemoteDotnetApi.Sync;

public class JobSynchronizer(IEnumerable<IJobSource> sources, JobStore store, ILogger<JobSynchronizer> logger)
{
    /// <summary>Refreshes the enabled sources that were not synchronized since <paramref name="notSince"/>.</summary>
    public Task SyncAsync(DateTimeOffset notSince, CancellationToken cancellationToken)
    {
        return Task.WhenAll(sources
            .Where(s => s.IsEnabled && !(store.GetSnapshot(s.Name)?.SyncedAt > notSince))
            .Select(s => SyncAsync(s, cancellationToken)));
    }

    private async Task SyncAsync(IJobSource source, CancellationToken cancellationToken)
    {
        try
        {
            var offers = await source.FetchAsync(cancellationToken);

            // The links end up on web pages: anything but http(s) is refused
            var safeOffers = offers.Where(o => IsWebLink(o.Url)).ToList();
            await store.ReplaceAsync(source.Name, safeOffers, cancellationToken);
            logger.LogInformation("{Source}: {Count} offers collected", source.Name, safeOffers.Count);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            // One failing source must not affect the others: its previous offers are kept
            logger.LogError(ex, "{Source}: the collection failed", source.Name);
        }
    }

    private static bool IsWebLink(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
}
