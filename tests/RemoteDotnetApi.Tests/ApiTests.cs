using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RemoteDotnetApi.Api;
using RemoteDotnetApi.Api.Missions;
using RemoteDotnetApi.Core.Missions;
using static RemoteDotnetApi.Tests.TestData;

namespace RemoteDotnetApi.Tests;

public sealed class ApiTests : IAsyncLifetime
{
    private const string Key = "test-key";
    private readonly WebApplicationFactory<Program> _factory = CreateFactory(Key);

    private static WebApplicationFactory<Program> CreateFactory(string? key) => new WebApplicationFactory<Program>()
        .WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("Storage:Path", TempPath());
            if (key is not null)
            {
                builder.UseSetting("Api:Keys:0", key);
            }

            // No network access during the tests
            builder.ConfigureTestServices(services => services.Remove(services.Single(
                s => s.ServiceType == typeof(IHostedService) && s.ImplementationType == typeof(SyncWorker))));
        });

    public async Task InitializeAsync()
    {
        var store = _factory.Services.GetRequiredService<IJobStore>();
        await store.ReplaceAsync("A",
        [
            Offer("1", title: ".NET Developer"),
            Offer("2", title: "Blazor Developer") with { Countries = ["FR"], IsRemote = false }
        ], default);
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private static async Task<HttpResponseMessage> Get(WebApplicationFactory<Program> factory, string url, string? key)
    {
        var client = factory.CreateClient();
        if (key is not null)
        {
            client.DefaultRequestHeaders.Add(ApiKeyFilter.HeaderName, key);
        }

        return await client.GetAsync(url);
    }

    [Theory]
    [InlineData("/api/jobs", 2)]
    [InlineData("/api/jobs?country=cm", 1)]
    [InlineData("/api/jobs?country=TN", 0)]
    [InlineData("/api/jobs?remote=false", 1)]
    [InlineData("/api/jobs?q=blazor", 1)]
    [InlineData("/api/jobs?contract=Internship", 0)]
    [InlineData("/api/jobs?page=9999999&pageSize=100", 2)]
    public async Task Search_filters_the_offers(string url, int expectedCount)
    {
        var response = await Get(_factory, url, Key);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(expectedCount, json.RootElement.GetProperty("totalCount").GetInt32());
    }

    [Theory]
    [InlineData("/api/jobs?country=US", HttpStatusCode.BadRequest)]
    [InlineData("/api/jobs?page=0", HttpStatusCode.BadRequest)]
    [InlineData("/api/jobs?pageSize=101", HttpStatusCode.BadRequest)]
    [InlineData("/api/jobs?contract=Unknown", HttpStatusCode.BadRequest)]
    [InlineData("/api/jobs/unknown", HttpStatusCode.NotFound)]
    [InlineData("/api/jobs/1", HttpStatusCode.OK)]
    [InlineData("/api/sources", HttpStatusCode.OK)]
    public async Task Returns_the_expected_status(string url, HttpStatusCode expected)
    {
        Assert.Equal(expected, (await Get(_factory, url, Key)).StatusCode);
    }

    [Theory]
    [InlineData("/api/jobs")]
    [InlineData("/api/jobs/1")]
    [InlineData("/api/sources")]
    public async Task Requires_a_valid_key(string url)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Get(_factory, url, null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Get(_factory, url, "wrong")).StatusCode);
    }

    [Fact]
    public async Task Refuses_everything_when_no_key_is_configured()
    {
        await using var factory = CreateFactory(null);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Get(factory, "/api/jobs", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Get(factory, "/health", null)).StatusCode);
    }
}
