using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using RemoteDotnetApi.Domain;
using RemoteDotnetApi.Sources;
using RemoteDotnetApi.Storage;

namespace RemoteDotnetApi.Tests;

public static class TestData
{
    public static JobOffer Offer(string id, string source = "A", string title = ".NET Developer", string company = "Contoso") => new()
    {
        Id = id,
        Source = source,
        Title = title,
        Company = company,
        Countries = ["CM"],
        IsRemote = true,
        PublishedAt = DateTimeOffset.UtcNow.AddDays(-1),
        Url = "https://example.com/job"
    };

    public static JobStore Store(TimeProvider? clock = null, string? path = null) => new(
        Options.Create(new StorageOptions { Path = path ?? TempPath() }),
        clock ?? TimeProvider.System,
        NullLogger<JobStore>.Instance);

    public static string TempPath() => Path.Combine(Path.GetTempPath(), "remote-dotnet-api-tests", $"{Guid.NewGuid():N}.json");
}

public class FakeClock(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;
    public override DateTimeOffset GetUtcNow() => Now;
}

public class FakeSource(string name, Func<IReadOnlyList<JobOffer>> fetch) : IJobSource
{
    public string Name => name;
    public bool IsEnabled { get; init; } = true;
    public int Calls { get; private set; }

    public Task<IReadOnlyList<JobOffer>> FetchAsync(CancellationToken cancellationToken)
    {
        Calls++;
        return Task.FromResult(fetch());
    }
}

public class StubHandler(Func<HttpRequestMessage, (HttpStatusCode Status, string Body)> respond) : HttpMessageHandler
{
    public List<HttpRequestMessage> Requests { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        var (status, body) = respond(request);
        return Task.FromResult(new HttpResponseMessage(status)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        });
    }

    public HttpClient CreateClient() => new(this) { BaseAddress = new Uri("https://source.test/") };
}
