using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using RemoteDotnetApi.Core.Missions;

namespace RemoteDotnetApi.Infrastructure.Missions;

/// <summary>
/// Official offers in France ("API Offres d'emploi v2"). Requires an account on https://francetravail.io
/// and the acceptance of the licence of the API.
/// </summary>
public class FranceTravailSource(HttpClient http, IOptions<FranceTravailOptions> options) : IJobSource
{
    private const string TokenUrl = "https://entreprise.francetravail.fr/connexion/oauth2/access_token?realm=%2Fpartenaire";
    private const int PageSize = 150;

    // The API refuses to go further than this position
    private const int MaxStart = 3000;

    private static readonly string[] _keywords = [".net", "c#"];

    private readonly FranceTravailOptions _options = options.Value;

    public string Name => "France Travail";
    public bool IsEnabled =>
        !string.IsNullOrWhiteSpace(_options.ClientId) &&
        !string.IsNullOrWhiteSpace(_options.ClientSecret);

    public async Task<IReadOnlyList<JobOffer>> FetchAsync(CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync(cancellationToken);
        var offers = new Dictionary<string, JobOffer>();

        foreach (var keyword in _keywords)
        {
            for (var start = 0; start <= MaxStart; start += PageSize)
            {
                var jobs = await SearchAsync(keyword, start, token, cancellationToken);
                foreach (var job in jobs.Where(j => DotNetFilter.Matches(j.Intitule) || DotNetFilter.Matches(j.Description)))
                {
                    var offer = ToOffer(job);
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

    private async Task<string> GetTokenAsync(CancellationToken cancellationToken)
    {
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = _options.ClientId!,
            ["client_secret"] = _options.ClientSecret!,
            ["scope"] = "api_offresdemploiv2 o2dsoffre"
        });

        using var response = await http.PostAsync(TokenUrl, content, cancellationToken);
        response.EnsureSuccessStatusCode();
        var token = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken);
        return token?.AccessToken ?? throw new InvalidOperationException("France Travail did not return an access token");
    }

    private async Task<FranceTravailJob[]> SearchAsync(string keyword, int start, string token, CancellationToken cancellationToken)
    {
        var query = $"partenaire/offresdemploi/v2/offres/search?motsCles={Uri.EscapeDataString(keyword)}&range={start}-{start + PageSize - 1}";
        using var request = new HttpRequestMessage(HttpMethod.Get, query);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        if (response.StatusCode == HttpStatusCode.NoContent)
        {
            return [];
        }

        var result = await response.Content.ReadFromJsonAsync<SearchResponse>(cancellationToken);
        return result?.Resultats ?? [];
    }

    private JobOffer ToOffer(FranceTravailJob job) => new()
    {
        Id = JobOffer.CreateId(Name, job.Id),
        Source = Name,
        Title = job.Intitule,
        Company = job.Entreprise?.Nom ?? "Entreprise non communiquée",
        Excerpt = Truncate(job.Description),
        Location = job.LieuTravail?.Libelle,
        Countries = ["FR"],
        Contract = job.TypeContrat switch
        {
            "CDI" => ContractType.FullTime,
            "CDD" or "MIS" => ContractType.Temporary,
            "LIB" => ContractType.Contract,
            _ => ContractType.Other
        },
        PublishedAt = job.DateCreation,
        Url = $"https://candidat.francetravail.fr/offres/recherche/detail/{Uri.EscapeDataString(job.Id)}"
    };

    private static string? Truncate(string? text) => text is { Length: > 300 } ? $"{text[..300].TrimEnd()}…" : text;

    private record TokenResponse([property: JsonPropertyName("access_token")] string? AccessToken);
    private record SearchResponse(FranceTravailJob[]? Resultats);
    private record NamedCompany(string? Nom);
    private record WorkPlace(string? Libelle);

    private record FranceTravailJob(
        string Id,
        string Intitule,
        string? Description,
        DateTimeOffset DateCreation,
        WorkPlace? LieuTravail,
        NamedCompany? Entreprise,
        string? TypeContrat);
}
