using System.Text.Json.Serialization;
using RemoteDotnetApi.Api;
using RemoteDotnetApi.Sources;
using RemoteDotnetApi.Storage;
using RemoteDotnetApi.Sync;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.Configure<ApiKeyOptions>(configuration.GetSection("Api"));
builder.Services.Configure<StorageOptions>(configuration.GetSection("Storage"));
builder.Services.Configure<SyncOptions>(configuration.GetSection("Sync"));
builder.Services.Configure<HimalayasOptions>(configuration.GetSection("Sources:Himalayas"));
builder.Services.Configure<FranceTravailOptions>(configuration.GetSection("Sources:FranceTravail"));
builder.Services.Configure<AdzunaOptions>(configuration.GetSection("Sources:Adzuna"));

AddSource<HimalayasSource>("https://himalayas.app/");
AddSource<FranceTravailSource>("https://api.francetravail.io/");
AddSource<AdzunaSource>("https://api.adzuna.com/");

builder.Services.AddSingleton<JobStore>();
builder.Services.AddSingleton<JobSynchronizer>();
builder.Services.AddHostedService<SyncWorker>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.MapOpenApi();
app.MapHealthChecks("/health");
app.MapJobsEndpoints();

app.Run();

void AddSource<TSource>(string baseAddress) where TSource : class, IJobSource
{
    // The timeouts are managed by the resilience handler, which also retries the transient errors
    // and waits for the Retry-After delay on a 429
    var client = builder.Services.AddHttpClient(typeof(TSource).Name, client =>
    {
        client.BaseAddress = new Uri(baseAddress);
        client.DefaultRequestHeaders.UserAgent.ParseAdd("job-collector/1.0");
        client.Timeout = Timeout.InfiniteTimeSpan;
    });
    client.AddStandardResilienceHandler(options => options.TotalRequestTimeout.Timeout = TimeSpan.FromMinutes(3));

    builder.Services.AddSingleton<IJobSource>(services => ActivatorUtilities.CreateInstance<TSource>(
        services,
        services.GetRequiredService<IHttpClientFactory>().CreateClient(typeof(TSource).Name)));
}
