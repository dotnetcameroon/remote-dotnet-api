using Microsoft.Extensions.Logging;

namespace RemoteDotnetApi.Core.Missions;

public record SyncResult(int Succeeded, int Failed)
{
    public bool AllFailed => Failed > 0 && Succeeded == 0;
}

public class JobSynchronizer(IEnumerable<IJobSource> sources, IJobStore store, ILogger<JobSynchronizer> logger)
{
    /// <summary>Refreshes the enabled sources that were not synchronized since <paramref name="notSince"/>.</summary>
    public async Task<SyncResult> SyncAsync(DateTimeOffset notSince, CancellationToken cancellationToken)
    {
        var results = await Task.WhenAll(sources
            .Where(s => s.IsEnabled && !(store.GetSnapshot(s.Name)?.SyncedAt > notSince))
            .Select(s => SyncAsync(s, cancellationToken)));

        return new SyncResult(results.Count(succeeded => succeeded), results.Count(succeeded => !succeeded));
    }

    private async Task<bool> SyncAsync(IJobSource source, CancellationToken cancellationToken)
    {
        try
        {
            var offers = await source.FetchAsync(cancellationToken);

            // The links end up on web pages: anything but http(s) is refused
            var safeOffers = offers.Where(o => IsWebLink(o.Url)).ToList();
            await store.ReplaceAsync(source.Name, safeOffers, cancellationToken);
            logger.LogInformation("{Source}: {Count} offers collected", source.Name, safeOffers.Count);
            return true;
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            // One failing source must not affect the others: its previous offers are kept
            logger.LogError(ex, "{Source}: the collection failed", source.Name);
            return false;
        }
    }

    private static bool IsWebLink(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
}
