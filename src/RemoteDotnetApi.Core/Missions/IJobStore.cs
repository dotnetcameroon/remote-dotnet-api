namespace RemoteDotnetApi.Core.Missions;

public record SourceSnapshot(DateTimeOffset SyncedAt, IReadOnlyList<JobOffer> Offers);

public interface IJobStore
{
    /// <summary>Restores the offers saved by a previous run.</summary>
    Task LoadAsync(CancellationToken cancellationToken);

    SourceSnapshot? GetSnapshot(string source);

    /// <summary>Returns the offers that can be displayed, most recent first.</summary>
    IReadOnlyList<JobOffer> GetOpenOffers();

    /// <summary>Replaces every offer of a source.</summary>
    Task ReplaceAsync(string source, IReadOnlyList<JobOffer> offers, CancellationToken cancellationToken);
}
