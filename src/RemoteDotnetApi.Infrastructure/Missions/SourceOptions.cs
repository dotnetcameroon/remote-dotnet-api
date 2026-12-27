namespace RemoteDotnetApi.Infrastructure.Missions;

public class HimalayasOptions
{
    public bool Enabled { get; set; } = true;

    /// <summary>Optional: raises the rate limits.</summary>
    public string? ApiKey { get; set; }

    /// <summary>Countries to search. Each search also returns the worldwide offers open to that country.</summary>
    public string[] SearchCountries { get; set; } = [];
    public int DelayBetweenRequestsMs { get; set; } = 1500;
}

public class FranceTravailOptions
{
    public string? ClientId { get; set; }
    public string? ClientSecret { get; set; }
}

public class AdzunaOptions
{
    public string? AppId { get; set; }
    public string? AppKey { get; set; }
    public string[] Countries { get; set; } = [];
    public int MaxPages { get; set; } = 5;
}
