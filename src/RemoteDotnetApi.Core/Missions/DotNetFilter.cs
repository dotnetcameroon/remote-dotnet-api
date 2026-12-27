using System.Text.RegularExpressions;

namespace RemoteDotnetApi.Core.Missions;

/// <summary>Search engines are fuzzy: this keeps only the offers that really are about .NET.</summary>
public static partial class DotNetFilter
{
    public static bool Matches(string? text) => text is not null && Pattern().IsMatch(text);

    // ".NET" must not be glued to a word, so that "example.net" is not a match
    [GeneratedRegex(@"(?<!\w)\.\s?net\b|\bdot\s?net\b|\basp\.net\b|\bvb\.net\b|(?<!\w)[cf]#|\bblazor\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();
}
