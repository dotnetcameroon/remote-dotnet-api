using Microsoft.Extensions.Options;
using RemoteDotnetApi.Core.Missions;

namespace RemoteDotnetApi.Api.Missions;

public class SyncOptions
{
    public int IntervalHours { get; set; } = 6;
}

public class SyncWorker(
    IJobStore store,
    JobSynchronizer synchronizer,
    IOptions<SyncOptions> options,
    TimeProvider clock) : BackgroundService
{
    // More frequent than the interval, so that a source that failed is retried sooner
    private static readonly TimeSpan _checkPeriod = TimeSpan.FromMinutes(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await store.LoadAsync(stoppingToken);

        using var timer = new PeriodicTimer(_checkPeriod, clock);
        do
        {
            await synchronizer.SyncAsync(clock.GetUtcNow().AddHours(-options.Value.IntervalHours), stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
