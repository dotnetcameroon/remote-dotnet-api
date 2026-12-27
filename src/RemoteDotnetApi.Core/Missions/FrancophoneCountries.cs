namespace RemoteDotnetApi.Core.Missions;

/// <param name="Code">ISO 3166-1 alpha-2 code.</param>
/// <param name="Name">English name, as used by the sources.</param>
/// <param name="UtcOffsets">Standard (non daylight saving) UTC offsets.</param>
public record Country(string Code, string Name, double[] UtcOffsets);

/// <summary>Countries where French is an official language or is widely used at work.</summary>
public static class FrancophoneCountries
{
    public static readonly Country[] All =
    [
        new("BE", "Belgium", [1]),
        new("BF", "Burkina Faso", [0]),
        new("BI", "Burundi", [2]),
        new("BJ", "Benin", [1]),
        new("CA", "Canada", [-8, -7, -6, -5, -4, -3.5]),
        new("CD", "Congo, The Democratic Republic of the", [1, 2]),
        new("CF", "Central African Republic", [1]),
        new("CG", "Congo", [1]),
        new("CH", "Switzerland", [1]),
        new("CI", "Côte d'Ivoire", [0]),
        new("CM", "Cameroon", [1]),
        new("DJ", "Djibouti", [3]),
        new("DZ", "Algeria", [1]),
        new("FR", "France", [1]),
        new("GA", "Gabon", [1]),
        new("GN", "Guinea", [0]),
        new("HT", "Haiti", [-5]),
        new("KM", "Comoros", [3]),
        new("LU", "Luxembourg", [1]),
        new("MA", "Morocco", [0, 1]),
        new("MC", "Monaco", [1]),
        new("MG", "Madagascar", [3]),
        new("ML", "Mali", [0]),
        new("MR", "Mauritania", [0]),
        new("MU", "Mauritius", [4]),
        new("NE", "Niger", [1]),
        new("RW", "Rwanda", [2]),
        new("SC", "Seychelles", [4]),
        new("SN", "Senegal", [0]),
        new("TD", "Chad", [1]),
        new("TG", "Togo", [0]),
        new("TN", "Tunisia", [1])
    ];

    private static readonly HashSet<string> _codes = All.Select(c => c.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);

    public static bool Contains(string code) => _codes.Contains(code);
}
