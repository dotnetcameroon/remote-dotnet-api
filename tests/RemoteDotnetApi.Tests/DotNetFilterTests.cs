using RemoteDotnetApi.Core.Missions;

namespace RemoteDotnetApi.Tests;

public class DotNetFilterTests
{
    [Theory]
    [InlineData("Senior .NET Developer")]
    [InlineData("Ingénieur développeur .Net confirmé")]
    [InlineData("Développeur C# / Angular")]
    [InlineData("F# engineer")]
    [InlineData("ASP.NET Core")]
    [InlineData("Dot Net Developer")]
    [InlineData("Engineer - . Net (Full-Stack)")]
    [InlineData("Développeur Blazor")]
    public void Accepts_dotnet_offers(string text) => Assert.True(DotNetFilter.Matches(text));

    [Theory]
    [InlineData("Java Developer")]
    [InlineData("Network engineer")]
    [InlineData("Community manager at example.net")]
    [InlineData("Internet marketing")]
    [InlineData("C++ developer")]
    [InlineData("")]
    [InlineData(null)]
    public void Refuses_the_others(string? text) => Assert.False(DotNetFilter.Matches(text));
}
