using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RemoteDotnetApi.Core.Missions;
using RemoteDotnetApi.Infrastructure.Missions;

// Collects every enabled source once, then stops. The exit code tells the scheduler whether it worked.
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});
builder.Services.AddMissions(builder.Configuration);

using var host = builder.Build();
await host.StartAsync();

var stopping = host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;
var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("RemoteDotnetApi.Collector");

try
{
    await host.Services.GetRequiredService<IJobStore>().LoadAsync(stopping);
    var now = host.Services.GetRequiredService<TimeProvider>().GetUtcNow();
    var result = await host.Services.GetRequiredService<JobSynchronizer>().SyncAsync(now, stopping);

    logger.LogInformation("Sources collected: {Succeeded}, failed: {Failed}", result.Succeeded, result.Failed);
    return result.AllFailed ? 1 : 0;
}
catch (OperationCanceledException) when (stopping.IsCancellationRequested)
{
    logger.LogWarning("The collection was interrupted");
    return 1;
}
finally
{
    await host.StopAsync();
}
