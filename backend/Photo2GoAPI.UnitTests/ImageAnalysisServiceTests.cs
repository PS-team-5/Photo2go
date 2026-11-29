using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Photo2GoAPI.Exceptions;
using Photo2GoAPI.Models;
using Photo2GoAPI.Services;
using Xunit;

namespace Photo2GoAPI.UnitTests;

public class ImageAnalysisServiceTests
{
    [Theory]
    [InlineData("0.7")]
    [InlineData("0.9")]
    [InlineData("1")]
    public async Task ValidateResult_AcceptsRecognizedConfidence(string value)
    {
        var confidence = ParseConfidence(value);

        var result = await AnalyzeAsync(confidence);

        Assert.Equal(confidence, result.Confidence);
        Assert.Equal("Cathedral", result.Name);
        Assert.Equal("Church", result.ObjectType);
        Assert.Equal("Classical", result.ArchitectureStyle);
        Assert.Equal("18th century", result.Period);
        Assert.Equal("Vilnius", result.City);
    }

    [Theory]
    [InlineData("name", null)]
    [InlineData("objectType", "")]
    [InlineData("architectureStyle", " ")]
    [InlineData("period", "\t")]
    [InlineData("city", "\n")]
    public async Task ValidateResult_RejectsBlankRequiredField(string field, string? value)
    {
        var exception = await Assert.ThrowsAsync<AiResponseFormatException>(
            () => AnalyzeAsync(0.9m, field, value));

        Assert.Equal("AI atsakymas nepilnas.", exception.Message);
    }

    [Theory]
    [InlineData("-0.0001")]
    [InlineData("1.0001")]
    public async Task ValidateResult_RejectsConfidenceOutsideAllowedRange(string value)
    {
        var exception = await Assert.ThrowsAsync<AiResponseFormatException>(
            () => AnalyzeAsync(ParseConfidence(value)));

        Assert.Equal("AI confidence turi buti tarp 0 ir 1.", exception.Message);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("0.6999")]
    public async Task ValidateResult_ReportsConfidenceBelowRecognitionThreshold(string value)
    {
        var confidence = ParseConfidence(value);

        var exception = await Assert.ThrowsAsync<ObjectNotRecognizedException>(
            () => AnalyzeAsync(confidence));

        Assert.Equal(confidence, exception.Confidence);
        Assert.Equal(0.7m, exception.MinimumConfidence);
    }

    private static decimal ParseConfidence(string value) =>
        decimal.Parse(value, CultureInfo.InvariantCulture);

    private static async Task<ImageAnalysisResult> AnalyzeAsync(
        decimal confidence, string? field = null, string? value = null)
    {
        var payload = new Dictionary<string, object?>
        {
            ["name"] = "Cathedral",
            ["objectType"] = "Church",
            ["architectureStyle"] = "Classical",
            ["period"] = "18th century",
            ["city"] = "Vilnius",
            ["confidence"] = confidence
        };

        if (field is not null)
        {
            payload[field] = value;
        }

        var service = new ImageAnalysisService(new StubImageAnalysisClient(JsonSerializer.Serialize(payload)));
        using var stream = new MemoryStream(new byte[] { 1 });
        var image = new FormFile(stream, 0, stream.Length, "image", "test.jpg");
        return await service.AnalyzeAsync(image);
    }

    private sealed class StubImageAnalysisClient(string json) : IImageAnalysisClient
    {
        public Task<AiImageAnalysisPayload> AnalyzeAsync(IFormFile image, CancellationToken cancellationToken) =>
            Task.FromResult(new AiImageAnalysisPayload { JsonPayload = json, Provider = "test" });
    }
}
