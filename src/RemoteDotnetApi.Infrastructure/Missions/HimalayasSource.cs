using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using RemoteDotnetApi.Core.Missions;

namespace RemoteDotnetApi.Infrastructure.Missions;

/// <summary>Remote offers. Documentation and terms: https://himalayas.app/api</summary>
public class HimalayasSource(HttpClient http, IOptions<HimalayasOptions> options) : IJobSource
{
    // Safety net against an endless pagination, far above the real volumes
    private const int MaxPagesPerCountry = 100;

    private readonly HimalayasOptions _options = options.Value;

    public string Name => "Himalayas";
    public bool IsEnabled => _options.Enabled;

    public async Task<IReadOnlyList<JobOffer>> FetchAsync(CancellationToken cancellationToken)
    {
        // The same worldwide offer is returned for several countries
        var offers = new Dictionary<string, JobOffer>();

        foreach (var country in _options.SearchCountries.Distinct())
        {
            for (var page = 1; ; page++)
            {
                if (page > MaxPagesPerCountry)
                {
                    throw new InvalidOperationException($"Himalayas returned more than {MaxPagesPerCountry} pages for {country}");
                }

                var jobs = await GetPageAsync(country, page, cancellationToken);

                // Pages can be short before the end: only an empty one marks the end
                if (jobs.Length == 0)
                {
                    break;
                }

                foreach (var offer in jobs.Select(ToOffer).OfType<JobOffer>())
                {
                    offers[offer.Id] = offer;
                }
            }
        }

        return [.. offers.Values];
    }

    private async Task<HimalayasJob[]> GetPageAsync(string country, int page, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"jobs/api/search?q=.net&country={country}&page={page}");
        if (!string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
        }

        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<HimalayasResponse>(cancellationToken);
        await Task.Delay(_options.DelayBetweenRequestsMs, cancellationToken);
        return result?.Jobs ?? throw new InvalidOperationException("Himalayas returned an unexpected response");
    }

    private JobOffer? ToOffer(HimalayasJob job)
    {
        // Categories look like "Senior-C#-Developer"
        var isDotNet = DotNetFilter.Matches(job.Title) ||
            (job.Categories ?? []).Any(c => DotNetFilter.Matches(c.Replace('-', ' ')));

        var countries = GetCountries(job);
        if (!isDotNet || countries.Length == 0)
        {
            return null;
        }

        return new JobOffer
        {
            Id = JobOffer.CreateId(Name, job.Guid),
            Source = Name,
            Title = job.Title,
            Company = job.CompanyName,
            Excerpt = job.Excerpt,
            Countries = countries,
            IsRemote = true,
            Contract = job.EmploymentType switch
            {
                "Full Time" => ContractType.FullTime,
                "Part Time" => ContractType.PartTime,
                "Contractor" => ContractType.Contract,
                "Temporary" => ContractType.Temporary,
                "Intern" => ContractType.Internship,
                _ => ContractType.Other
            },
            Salary = job.MinSalary is null && job.MaxSalary is null
                ? null
                : new Salary(job.MinSalary, job.MaxSalary, job.Currency, job.SalaryPeriod),
            PublishedAt = DateTimeOffset.FromUnixTimeSeconds(job.PubDate),
            ExpiresAt = job.ExpiryDate is { } expiry ? DateTimeOffset.FromUnixTimeSeconds(expiry) : null,
            Url = job.ApplicationLink
        };
    }

    // Rule given by the documentation: both restrictions apply, and an empty list means no restriction
    private static string[] GetCountries(HimalayasJob job)
    {
        var locations = job.LocationRestrictions ?? [];
        var offsets = job.TimezoneRestrictions ?? [];
        return
        [
            .. FrancophoneCountries.All
                .Where(c => locations.Length == 0 || locations.Contains(c.Name, StringComparer.OrdinalIgnoreCase))
                .Where(c => offsets.Length == 0 || c.UtcOffsets.Any(offsets.Contains))
                .Select(c => c.Code)
        ];
    }

    private record HimalayasResponse(HimalayasJob[]? Jobs);

    private record HimalayasJob(
        string Guid,
        string Title,
        string? Excerpt,
        string CompanyName,
        string? EmploymentType,
        decimal? MinSalary,
        decimal? MaxSalary,
        string? Currency,
        string? SalaryPeriod,
        string[]? LocationRestrictions,
        double[]? TimezoneRestrictions,
        string[]? Categories,
        long PubDate,
        long? ExpiryDate,
        string ApplicationLink);
}
