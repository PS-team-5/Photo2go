using System.Globalization;
using System.Reflection;
using Photo2GoAPI.Services;
using Xunit;

namespace Photo2GoAPI.UnitTests;

public class SimilarPlaceAlgorithServiceTests
{
    private static readonly Func<string?, string?, decimal> ComputeFieldSimilarity =
        typeof(SimilarPlaceAlgorithService)
            .GetMethod("ComputeFieldSimilarity", BindingFlags.NonPublic | BindingFlags.Static)!
            .CreateDelegate<Func<string?, string?, decimal>>();

    [Theory]
    [InlineData(null, "Gothic", "0")]
    [InlineData("Gothic", "", "0")]
    [InlineData(" ", "\t", "0")]
    [InlineData(" UNKNOWN ", "unknown", "0")]
    [InlineData("Gothic", "N/A", "0")]
    [InlineData("NA", "Gothic", "0")]
    [InlineData("Gothic", "null", "0")]
    [InlineData("?", "Gothic", "0")]
    [InlineData("  GOTHIC ", "gothic", "1")]
    [InlineData("Baroque/Renaissance", "Renaissance", "0.5")]
    [InlineData("Renaissance", "Baroque/Renaissance", "0.5")]
    [InlineData("gothic/gothic/baroque", "baroque gothic", "1")]
    [InlineData("The Cathedral of Saint Anne", "Anne Cathedral", "1")]
    [InlineData("Gothic", "Baroque", "0")]
    [InlineData("...!", "Gothic", "0")]
    [InlineData("Gothic", "a / st", "0")]
    public void ComputeFieldSimilarity_ReturnsExpectedScore(string? left, string? right, string expected)
    {
        var score = ComputeFieldSimilarity(left, right);

        Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), score);
    }
}
