using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using RemoteDotnetApi.Core.Missions;

namespace RemoteDotnetApi.Infrastructure.Missions;

/// <summary>Documentation and terms: https://developer.adzuna.com. Requires a key.</summary>
public class AdzunaSource(HttpClient http, IOptions<AdzunaOptions> options) : IJobSource
{
    private const int PageSize = 50;

    private readonly AdzunaOptions _options = options.Value;

    public string Name => "Adzuna";
    public bool IsEnabled =>
        !string.IsNullOrWhiteSpace(_options.AppId) &&
        !string.IsNullOrWhiteSpace(_options.AppKey);

    public async Task<IReadOnlyList<JobOffer>> FetchAsync(CancellationToken cancellationToken)
    {
        var offers = new Dictionary<string, JobOffer>();
        foreach (var country in _options.Countries.Distinct())
        {
            // The free quota is small: only the most recent offers are read
            for (var page = 1; page <= _options.MaxPages; page++)
            {
                var url = $"v1/api/jobs/{country.ToLowerInvariant()}/search/{page}" +
                    $"?app_id={Uri.EscapeDataString(_options.AppId!)}&app_key={Uri.EscapeDataString(_options.AppKey!)}" +
                    $"&results_per_page={PageSize}&what_or={Uri.EscapeDataString(".net c# dotnet")}&sort_by=date&content-type=application/json";

                var response = await http.GetFromJsonAsync<AdzunaResponse>(url, cancellationToken);
                var jobs = response?.Results ?? throw new InvalidOperationException("Adzuna returned an unexpected response");
                foreach (var job in jobs.Where(j => DotNetFilter.Matches(j.Title) || DotNetFilter.Matches(j.Description)))
                {
                    var offer = ToOffer(job, country.ToUpperInvariant());
                    offers[offer.Id] = offer;
                }

                if (jobs.Length < PageSize)
                {
                    break;
                }
            }
        }

        return [.. offers.Values];
    }

    private JobOffer ToOffer(AdzunaJob job, string country) => new()
    {
        Id = JobOffer.CreateId(Name, job.Id),
        Source = Name,
        Title = job.Title,
        Company = job.Company?.DisplayName ?? "Entreprise non communiquée",
        Excerpt = job.Description,
        Location = job.Location?.DisplayName,
        Countries = [country],
        Contract = (job.ContractType, job.ContractTime) switch
        {
            ("contract", _) => ContractType.Contract,
            (_, "part_time") => ContractType.PartTime,
            ("permanent", _) or (_, "full_time") => ContractType.FullTime,
            _ => ContractType.Other
        },
        PublishedAt = job.Created,
        Url = job.RedirectUrl
    };

    private record AdzunaResponse(AdzunaJob[]? Results);
    private record Named([property: JsonPropertyName("display_name")] string? DisplayName);

    private record AdzunaJob(
        string Id,
        string Title,
        string? Description,
        DateTimeOffset Created,
        Named? Company,
        Named? Location,
        [property: JsonPropertyName("contract_type")] string? ContractType,
        [property: JsonPropertyName("contract_time")] string? ContractTime,
        [property: JsonPropertyName("redirect_url")] string RedirectUrl);
}
