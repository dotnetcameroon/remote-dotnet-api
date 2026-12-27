using System.Net;
using Microsoft.Extensions.Options;
using RemoteDotnetApi.Core.Missions;
using RemoteDotnetApi.Infrastructure.Missions;

namespace RemoteDotnetApi.Tests;

public class SourcesTests
{
    private const string EmptyPage = """{ "jobs": [] }""";

    private static string HimalayasPage(string title, string locations = "[]", string timezones = "[]", string categories = "[]") => $$"""
        { "jobs": [ {
            "guid": "https://himalayas.app/companies/contoso/jobs/dev", "title": "{{title}}", "excerpt": "Résumé",
            "companyName": "Contoso", "employmentType": "Contractor", "minSalary": 35, "maxSalary": 40.5,
            "currency": "EUR", "salaryPeriod": "hourly", "locationRestrictions": {{locations}},
            "timezoneRestrictions": {{timezones}}, "categories": {{categories}},
            "pubDate": 1795826440, "expiryDate": 1800468550,
            "applicationLink": "https://himalayas.app/companies/contoso/jobs/dev?utm_source=api" } ] }
        """;

    private static async Task<IReadOnlyList<JobOffer>> FetchHimalayas(string firstPage)
    {
        var handler = new StubHandler(r => (HttpStatusCode.OK, r.RequestUri!.Query.Contains("page=1") ? firstPage : EmptyPage));
        var options = Options.Create(new HimalayasOptions { SearchCountries = ["FR", "CM"], DelayBetweenRequestsMs = 0 });
        return await new HimalayasSource(handler.CreateClient(), options).FetchAsync(default);
    }

    [Fact]
    public async Task Himalayas_maps_an_offer_returned_for_two_countries_once()
    {
        var offer = Assert.Single(await FetchHimalayas(HimalayasPage(".NET Developer", """["France", "Cameroon", "Germany"]""")));

        Assert.Equal(["CM", "FR"], offer.Countries);
        Assert.Equal(ContractType.Contract, offer.Contract);
        Assert.Equal(new Salary(35, 40.5m, "EUR", "hourly"), offer.Salary);
        Assert.Equal("https://himalayas.app/companies/contoso/jobs/dev?utm_source=api", offer.Url);
        Assert.True(offer.IsRemote);
    }

    [Fact]
    public async Task Himalayas_offer_without_restriction_is_open_to_every_country()
    {
        var offer = Assert.Single(await FetchHimalayas(HimalayasPage(".NET Developer")));
        Assert.Equal(FrancophoneCountries.All.Length, offer.Countries.Length);
    }

    [Fact]
    public async Task Himalayas_applies_the_timezone_restriction()
    {
        var offer = Assert.Single(await FetchHimalayas(HimalayasPage(".NET Developer", """["France", "Canada"]""", "[-5]")));
        Assert.Equal(["CA"], offer.Countries);
    }

    [Theory]
    [InlineData("Java Developer", "[]", "[]")]
    [InlineData(".NET Developer", """["Germany"]""", "[]")]
    public async Task Himalayas_ignores_irrelevant_offers(string title, string locations, string timezones)
    {
        Assert.Empty(await FetchHimalayas(HimalayasPage(title, locations, timezones)));
    }

    [Fact]
    public async Task Himalayas_uses_the_categories_when_the_title_is_generic()
    {
        Assert.Single(await FetchHimalayas(HimalayasPage("Software Engineer", categories: """["Senior-C#-Developer"]""")));
    }

    [Fact]
    public async Task Himalayas_fails_when_a_page_fails()
    {
        var handler = new StubHandler(r => r.RequestUri!.Query.Contains("page=1")
            ? (HttpStatusCode.OK, HimalayasPage(".NET Developer"))
            : (HttpStatusCode.InternalServerError, ""));
        var options = Options.Create(new HimalayasOptions { SearchCountries = ["FR"], DelayBetweenRequestsMs = 0 });

        await Assert.ThrowsAsync<HttpRequestException>(() => new HimalayasSource(handler.CreateClient(), options).FetchAsync(default));
    }

    [Fact]
    public async Task FranceTravail_authenticates_then_maps_the_offers()
    {
        var handler = new StubHandler(r => r.Method == HttpMethod.Post
            ? (HttpStatusCode.OK, """{ "access_token": "token" }""")
            : (HttpStatusCode.PartialContent, """
                { "resultats": [
                    { "id": "123ABC", "intitule": "Développeur C#", "description": "Poste", "dateCreation": "2026-12-01T10:00:00.000Z",
                      "lieuTravail": { "libelle": "69 - LYON" }, "entreprise": { "nom": "Contoso" }, "typeContrat": "CDI" },
                    { "id": "456", "intitule": "Boulanger", "description": "Pain", "dateCreation": "2026-12-01T10:00:00.000Z" } ] }
                """));
        var options = Options.Create(new FranceTravailOptions { ClientId = "id", ClientSecret = "secret" });

        var offer = Assert.Single(await new FranceTravailSource(handler.CreateClient(), options).FetchAsync(default));

        Assert.Equal("Développeur C#", offer.Title);
        Assert.Equal("69 - LYON", offer.Location);
        Assert.Equal(["FR"], offer.Countries);
        Assert.Equal("https://candidat.francetravail.fr/offres/recherche/detail/123ABC", offer.Url);
        Assert.All(handler.Requests.Skip(1), r => Assert.Equal("Bearer token", r.Headers.Authorization!.ToString()));
    }

    [Fact]
    public async Task Adzuna_maps_the_offers()
    {
        var handler = new StubHandler(_ => (HttpStatusCode.OK, """
            { "results": [ { "id": "1", "title": "Développeur .NET", "description": "Poste", "created": "2026-12-01T10:00:00Z",
              "company": { "display_name": "Contoso" }, "location": { "display_name": "Bruxelles" },
              "contract_type": "permanent", "redirect_url": "https://www.adzuna.be/details/1" } ] }
            """));
        var options = Options.Create(new AdzunaOptions { AppId = "id", AppKey = "key", Countries = ["BE"] });

        var offer = Assert.Single(await new AdzunaSource(handler.CreateClient(), options).FetchAsync(default));

        Assert.Equal(("Contoso", "Bruxelles", ContractType.FullTime), (offer.Company, offer.Location, offer.Contract));
        Assert.Equal(["BE"], offer.Countries);
    }

    [Fact]
    public void Sources_without_credentials_are_disabled()
    {
        Assert.False(new FranceTravailSource(new HttpClient(), Options.Create(new FranceTravailOptions())).IsEnabled);
        Assert.False(new AdzunaSource(new HttpClient(), Options.Create(new AdzunaOptions())).IsEnabled);
    }
}
