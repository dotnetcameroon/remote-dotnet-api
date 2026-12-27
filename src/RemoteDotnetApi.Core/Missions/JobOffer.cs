using System.Security.Cryptography;
using System.Text;

namespace RemoteDotnetApi.Core.Missions;

public enum ContractType
{
    FullTime,
    PartTime,
    Contract,
    Temporary,
    Internship,
    Other
}

public record Salary(decimal? Min, decimal? Max, string? Currency, string? Period);

public record JobOffer
{
    public required string Id { get; init; }

    /// <summary>Name of the source, which consumers must display next to the offer.</summary>
    public required string Source { get; init; }
    public required string Title { get; init; }
    public required string Company { get; init; }
    public string? Excerpt { get; init; }
    public string? Location { get; init; }

    /// <summary>ISO codes of the French-speaking countries whose residents can apply.</summary>
    public required string[] Countries { get; init; }
    public bool IsRemote { get; init; }
    public ContractType Contract { get; init; }
    public Salary? Salary { get; init; }
    public DateTimeOffset PublishedAt { get; init; }
    public DateTimeOffset? ExpiresAt { get; init; }

    /// <summary>Original advert. Consumers must use it, unchanged, for the "Apply" link.</summary>
    public required string Url { get; init; }

    public static string CreateId(string source, string externalId)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{source}:{externalId}"));
        return Convert.ToHexStringLower(hash.AsSpan(0, 10));
    }
}
