using System.Collections.Concurrent;
using System.Text.Json;
using RemoteDotnetApi.Domain;
using Microsoft.Extensions.Options;

namespace RemoteDotnetApi.Storage;

public class StorageOptions
{
    public string Path { get; set; } = "data/jobs.json";

    /// <summary>
    /// The offers of a source that has not been refreshed for this long are hidden,
    /// because nothing tells anymore whether they are still open.
    /// </summary>
    public int MaxAgeHours { get; set; } = 48;
}

public record SourceSnapshot(DateTimeOffset SyncedAt, IReadOnlyList<JobOffer> Offers);

/// <summary>
/// Keeps the offers in memory: there are only a few hundred of them and they can all be collected again.
/// A JSON file lets them survive a restart.
/// </summary>
public class JobStore(IOptions<StorageOptions> options, TimeProvider clock, ILogger<JobStore> logger)
{
    private readonly ConcurrentDictionary<string, SourceSnapshot> _snapshots = new();
    private readonly SemaphoreSlim _fileLock = new(1, 1);
    private readonly string _path = System.IO.Path.GetFullPath(options.Value.Path);

    public SourceSnapshot? GetSnapshot(string source) => _snapshots.GetValueOrDefault(source);

    public IReadOnlyList<JobOffer> GetOpenOffers()
    {
        var now = clock.GetUtcNow();
        var oldest = now.AddHours(-options.Value.MaxAgeHours);
        var offers = _snapshots.Values
            .Where(s => s.SyncedAt >= oldest)
            .SelectMany(s => s.Offers)
            .Where(o => o.ExpiresAt is null || o.ExpiresAt > now)
            .ToList();

        // The same offer can be published on several sources: the most recent advert wins.
        // Within a source both are kept, they are usually two positions in different cities.
        return
        [
            .. offers
                .GroupBy(o => (Normalize(o.Title), Normalize(o.Company)))
                .SelectMany(g =>
                {
                    var source = g.MaxBy(o => o.PublishedAt)!.Source;
                    return g.Where(o => o.Source == source);
                })
                .OrderByDescending(o => o.PublishedAt)
                .ThenBy(o => o.Id, StringComparer.Ordinal)
        ];
    }

    public async Task ReplaceAsync(string source, IReadOnlyList<JobOffer> offers, CancellationToken cancellationToken)
    {
        _snapshots[source] = new SourceSnapshot(clock.GetUtcNow(), offers);

        await _fileLock.WaitAsync(cancellationToken);
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(_path)!);

            // Written aside then moved, so that a crash cannot leave a truncated file
            var temporaryPath = $"{_path}.tmp";
            await File.WriteAllBytesAsync(temporaryPath, JsonSerializer.SerializeToUtf8Bytes(_snapshots), cancellationToken);
            File.Move(temporaryPath, _path, overwrite: true);
        }
        finally
        {
            _fileLock.Release();
        }
    }

    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_path))
        {
            return;
        }

        try
        {
            await using var file = File.OpenRead(_path);
            var snapshots = await JsonSerializer.DeserializeAsync<Dictionary<string, SourceSnapshot>>(file, cancellationToken: cancellationToken);
            foreach (var (source, snapshot) in snapshots ?? [])
            {
                _snapshots[source] = snapshot;
            }
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Ignoring the unreadable file {Path}: the offers will be collected again", _path);
        }
    }

    private static string Normalize(string text) =>
        string.Concat(text.Where(char.IsLetterOrDigit)).ToUpperInvariant();
}
