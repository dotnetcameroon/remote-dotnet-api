using RemoteDotnetApi.Domain;

namespace RemoteDotnetApi.Sources;

public interface IJobSource
{
    string Name { get; }

    /// <summary>False when the source is turned off or its credentials are missing.</summary>
    bool IsEnabled { get; }

    /// <summary>
    /// Returns every open offer of the source. Must throw when the collection is incomplete:
    /// the offers missing from the result are considered closed and are removed.
    /// </summary>
    Task<IReadOnlyList<JobOffer>> FetchAsync(CancellationToken cancellationToken);
}
