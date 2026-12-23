using RemoteDotnetApi.Domain;
using RemoteDotnetApi.Sources;
using RemoteDotnetApi.Storage;
using Microsoft.AspNetCore.Http.HttpResults;

namespace RemoteDotnetApi.Api;

public record PagedResponse<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize, int TotalPages);

public record SourceStatus(string Name, bool IsEnabled, DateTimeOffset? LastSyncedAt, int OfferCount);

public static class JobsEndpoints
{
    private const int MaxPageSize = 100;

    public static void MapJobsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var api = endpoints.MapGroup("/api").AddEndpointFilter<ApiKeyFilter>();
        api.MapGet("/jobs", Search).WithSummary("Search the open offers, most recent first");
        api.MapGet("/jobs/{id}", GetById).WithSummary("Get one open offer");
        api.MapGet("/sources", GetSources).WithSummary("Get the state of each source");
    }

    private static Results<Ok<PagedResponse<JobOffer>>, ProblemHttpResult> Search(
        JobStore store,
        string? q,
        string? country,
        bool? remote,
        ContractType? contract,
        int page = 1,
        int pageSize = 20)
    {
        if (page < 1 || pageSize is < 1 or > MaxPageSize)
        {
            return TypedResults.Problem(
                $"page must be at least 1 and pageSize between 1 and {MaxPageSize}",
                statusCode: StatusCodes.Status400BadRequest);
        }

        if (!string.IsNullOrEmpty(country) && !FrancophoneCountries.Contains(country))
        {
            return TypedResults.Problem(
                "country must be the ISO code of a French-speaking country, such as CM or FR",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var offers = store.GetOpenOffers()
            .Where(o => string.IsNullOrWhiteSpace(q) || MatchesText(o, q.Trim()))
            .Where(o => string.IsNullOrEmpty(country) || o.Countries.Contains(country, StringComparer.OrdinalIgnoreCase))
            .Where(o => remote is null || o.IsRemote == remote)
            .Where(o => contract is null || o.Contract == contract)
            .ToList();

        return TypedResults.Ok(new PagedResponse<JobOffer>(
            [.. offers.Skip((int)Math.Min((page - 1L) * pageSize, int.MaxValue)).Take(pageSize)],
            offers.Count,
            page,
            pageSize,
            (int)Math.Ceiling(offers.Count / (double)pageSize)));
    }

    private static Results<Ok<JobOffer>, NotFound> GetById(JobStore store, string id)
    {
        var offer = store.GetOpenOffers().FirstOrDefault(o => o.Id == id);
        return offer is null ? TypedResults.NotFound() : TypedResults.Ok(offer);
    }

    private static Ok<SourceStatus[]> GetSources(IEnumerable<IJobSource> sources, JobStore store)
    {
        return TypedResults.Ok(sources
            .Select(s =>
            {
                var snapshot = store.GetSnapshot(s.Name);
                return new SourceStatus(s.Name, s.IsEnabled, snapshot?.SyncedAt, snapshot?.Offers.Count ?? 0);
            })
            .ToArray());
    }

    private static bool MatchesText(JobOffer offer, string text) =>
        offer.Title.Contains(text, StringComparison.OrdinalIgnoreCase) ||
        offer.Company.Contains(text, StringComparison.OrdinalIgnoreCase) ||
        offer.Excerpt?.Contains(text, StringComparison.OrdinalIgnoreCase) == true;
}
