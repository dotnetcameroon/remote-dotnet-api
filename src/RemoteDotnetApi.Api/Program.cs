using System.Text.Json.Serialization;
using RemoteDotnetApi.Api;
using RemoteDotnetApi.Api.Missions;
using RemoteDotnetApi.Infrastructure.Missions;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

builder.Services.Configure<ApiKeyOptions>(configuration.GetSection("Api"));
builder.Services.Configure<SyncOptions>(configuration.GetSection("Sync"));
builder.Services.AddMissions(configuration);

// The offers are kept in the memory of the API, so it still has to collect them itself.
// To be removed once they are stored in SQL Server: the collector will then be the only one to do it.
builder.Services.AddHostedService<SyncWorker>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.MapOpenApi();
app.MapHealthChecks("/health");
app.MapJobsEndpoints();

app.Run();
