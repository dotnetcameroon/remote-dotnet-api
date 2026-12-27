using Microsoft.Extensions.Logging.Abstractions;
using RemoteDotnetApi.Core.Missions;
using static RemoteDotnetApi.Tests.TestData;

namespace RemoteDotnetApi.Tests;

public class JobStoreTests
{
    private readonly FakeClock _clock = new(DateTimeOffset.UtcNow);

    [Fact]
    public async Task Hides_expired_offers()
    {
        var store = Store(_clock);
        await store.ReplaceAsync("A", [Offer("1") with { ExpiresAt = _clock.Now.AddHours(1) }], default);
        Assert.Single(store.GetOpenOffers());

        _clock.Now = _clock.Now.AddHours(2);
        Assert.Empty(store.GetOpenOffers());
    }

    [Fact]
    public async Task Hides_the_offers_of_a_source_that_is_not_refreshed_anymore()
    {
        var store = Store(_clock);
        await store.ReplaceAsync("A", [Offer("1")], default);

        _clock.Now = _clock.Now.AddHours(49);
        Assert.Empty(store.GetOpenOffers());
    }

    [Fact]
    public async Task Removes_duplicates_between_sources_but_not_within_a_source()
    {
        var store = Store(_clock);
        await store.ReplaceAsync("A", [Offer("1") with { Location = "Lyon" }, Offer("2") with { Location = "Paris" }], default);
        await store.ReplaceAsync("B", [Offer("3", "B", ".net developer", "CONTOSO") with { PublishedAt = _clock.Now.AddDays(-9) }], default);

        Assert.Equal(["1", "2"], store.GetOpenOffers().Select(o => o.Id).Order());
    }

    [Fact]
    public async Task Survives_a_restart()
    {
        var path = TempPath();
        await Store(_clock, path).ReplaceAsync("A", [Offer("1")], default);

        var restarted = Store(_clock, path);
        await restarted.LoadAsync(default);
        Assert.Equal("1", Assert.Single(restarted.GetOpenOffers()).Id);
    }

    [Fact]
    public async Task Ignores_a_corrupted_file()
    {
        var path = TempPath();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path, "{ not json");

        var store = Store(_clock, path);
        await store.LoadAsync(default);
        Assert.Empty(store.GetOpenOffers());
    }

    [Fact]
    public async Task A_failing_source_keeps_its_offers_and_does_not_block_the_others()
    {
        var store = Store(_clock);
        await store.ReplaceAsync("A", [Offer("1")], default);
        IJobSource[] sources =
        [
            new FakeSource("A", () => throw new HttpRequestException("down")),
            new FakeSource("B", () => [Offer("2", "B", "C# Developer")])
        ];

        await new JobSynchronizer(sources, store, NullLogger<JobSynchronizer>.Instance).SyncAsync(_clock.Now, default);

        Assert.Equal(["1", "2"], store.GetOpenOffers().Select(o => o.Id).Order());
    }

    [Fact]
    public async Task Skips_disabled_and_recently_synchronized_sources()
    {
        var store = Store(_clock);
        await store.ReplaceAsync("Recent", [], default);
        var recent = new FakeSource("Recent", () => []);
        var disabled = new FakeSource("Disabled", () => []) { IsEnabled = false };

        await new JobSynchronizer([recent, disabled], store, NullLogger<JobSynchronizer>.Instance)
            .SyncAsync(_clock.Now.AddHours(-6), default);

        Assert.Equal((0, 0), (recent.Calls, disabled.Calls));
    }

    [Fact]
    public async Task Refuses_links_that_are_not_web_links()
    {
        var store = Store(_clock);
        var source = new FakeSource("A", () => [Offer("1") with { Url = "javascript:alert(1)" }]);

        await new JobSynchronizer([source], store, NullLogger<JobSynchronizer>.Instance).SyncAsync(_clock.Now, default);

        Assert.Empty(store.GetOpenOffers());
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]
    [InlineData(true, true, true)]
    public async Task Reports_when_every_source_failed(bool firstFails, bool secondFails, bool expected)
    {
        FakeSource Source(string name, bool fails) =>
            new(name, () => fails ? throw new HttpRequestException("down") : []);

        var result = await new JobSynchronizer(
            [Source("A", firstFails), Source("B", secondFails)],
            Store(_clock),
            NullLogger<JobSynchronizer>.Instance).SyncAsync(_clock.Now, default);

        Assert.Equal(expected, result.AllFailed);
    }

    [Fact]
    public async Task Does_not_report_a_failure_when_no_source_is_enabled()
    {
        var disabled = new FakeSource("A", () => []) { IsEnabled = false };

        var result = await new JobSynchronizer([disabled], Store(_clock), NullLogger<JobSynchronizer>.Instance)
            .SyncAsync(_clock.Now, default);

        Assert.Equal(new SyncResult(0, 0), result);
        Assert.False(result.AllFailed);
    }
}
