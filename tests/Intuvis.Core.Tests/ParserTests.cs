using System.Text;
using Xunit;

namespace Intuvis.Core.Tests;

public sealed class ParserTests
{
    [Theory]
    [InlineData("1")]
    [InlineData("1.0")]
    [InlineData("1e0")]
    [InlineData("10e-1")]
    [InlineData("100.00e-2")]
    public void AcceptsEquivalentIntegralVersionRepresentations(string literal) =>
        Valid(DocumentCorpus.Minimal.Replace("\"schemaVersion\":1", "\"schemaVersion\":" + literal));

    [Theory]
    [InlineData("2")]
    [InlineData("0")]
    [InlineData("1.5")]
    [InlineData("1.000000000000000000000000000000000001")]
    [InlineData("0.999999999999999999999999999999999999999")]
    [InlineData("1e-999999999")]
    [InlineData("1e999999999")]
    [InlineData("\"1\"")]
    [InlineData("null")]
    public void RejectsUnsupportedOrNonIntegralVersion(string literal) =>
        Invalid(DocumentCorpus.Minimal.Replace("\"schemaVersion\":1", "\"schemaVersion\":" + literal));

    [Fact]
    public void PropertiesNeedNotAppearInAnyParticularOrder() =>
        Valid("""{"title":"Title","slides":[{"title":"Slide","elements":[{"text":"x","role":"body","id":"body","kind":"text"}],"id":"s"}],"schemaVersion":1}""");

    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("{\"schemaVersion\":1,\"schemaVersion\":1}")]
    [InlineData("{\"schemaVersion\":1,\"\\u0073chemaVersion\":1}")]
    public void RejectsMalformedOrDuplicateDocuments(string json) => Invalid(json);

    [Fact]
    public void RejectsDuplicateEscapedElementProperties() => Invalid(
        DocumentCorpus.Minimal.Replace("\"id\":\"body\"", "\"id\":\"body\",\"\\u0069d\":\"body\""));

    [Theory]
    [InlineData("\"schemaVersion\":1", "\"SchemaVersion\":1")]
    [InlineData("\"schemaVersion\":1,", "")]
    [InlineData("\"kind\":\"text\"", "\"kind\":\"script\"")]
    [InlineData("\"kind\":\"text\"", "\"kind\":\"text\",\"path\":\"C:/private.txt\"")]
    [InlineData("\"kind\":\"text\"", "\"kind\":\"text\",\"url\":\"https://example.com/\"")]
    [InlineData("\"role\":\"body\"", "\"role\":null")]
    [InlineData("\"role\":\"body\",", "")]
    [InlineData("\"text\":\"First\"", "\"text\":null")]
    [InlineData("\"text\":\"First\"", "\"text\":\"First\",")]
    [InlineData("\"text\":\"First\"", "\"text\":/*comment*/\"First\"")]
    [InlineData("\"elements\":[", "\"elements\":[null,")]
    [InlineData("\"slides\":[", "\"slides\":[null,")]
    [InlineData("\"title\":\"Title\"", "\"title\":\"\\uD800\"")]
    [InlineData("\"title\":\"Title\"", "\"title\":\"\\uDC00\"")]
    [InlineData("\"title\":\"Title\"", "\"title\":\"  \"")]
    [InlineData("\"id\":\"body\"", "\"id\":\"1body\"")]
    [InlineData("\"id\":\"body\"", "\"id\":\"a b\"")]
    [InlineData("\"id\":\"body\"", "\"id\":\"á\"")]
    public void RejectsClosedContractViolations(string from, string to) =>
        Invalid(DocumentCorpus.Minimal.Replace(from, to));

    [Fact]
    public void RejectsInvalidRawUtf8WithoutLeakingException()
    {
        var bytes = Encoding.UTF8.GetBytes(DocumentCorpus.Minimal);
        var at = Array.IndexOf(bytes, (byte)'F');
        Assert.True(at >= 0);
        bytes[at] = 0xFF;
        Rejected(Load(bytes));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AppliesInputBudgetIncludingBom(bool bom)
    {
        Accepted(Load(DocumentCorpus.Padded(DocumentCorpus.MaxBytes, bom)));
        Rejected(Load(DocumentCorpus.Padded(DocumentCorpus.MaxBytes + 1, bom)));
    }

    [Fact]
    public void RejectsRepeatedBom()
    {
        var bytes = new byte[] { 0xEF, 0xBB, 0xBF, 0xEF, 0xBB, 0xBF }
            .Concat(Encoding.UTF8.GetBytes(DocumentCorpus.Minimal)).ToArray();
        Rejected(Load(bytes));
    }

    [Fact]
    public void RejectsExcessiveJsonDepth()
    {
        var input = string.Concat(Enumerable.Repeat("[", 33)) + "1" + string.Concat(Enumerable.Repeat("]", 33));
        Rejected(Load(Encoding.UTF8.GetBytes(input)));
    }

    [Theory]
    [InlineData(200, true)]
    [InlineData(201, false)]
    public void CountsUnicodeScalarsRatherThanUtf16Units(int length, bool expected)
    {
        var json = DocumentCorpus.Mutate(d => d["title"] = string.Concat(Enumerable.Repeat("😀", length)));
        Assert.Equal(expected, Load(Encoding.UTF8.GetBytes(json)).Success);
    }

    [Theory]
    [InlineData(20_000, true)]
    [InlineData(20_001, false)]
    public void AppliesTextLimit(int length, bool expected)
    {
        var json = DocumentCorpus.Mutate(d => DocumentCorpus.Element(d)["text"] = new string('x', length));
        Assert.Equal(expected, Load(Encoding.UTF8.GetBytes(json)).Success);
    }

    private static void Accepted(LoadResult result)
    {
        Assert.True(result.Success, string.Join("; ", result.Diagnostics.Select(d => $"{d.Code}:{d.Path}:{d.Message}")));
        Assert.NotNull(result.Document);
        Assert.Empty(result.Diagnostics);
    }

    private static void Rejected(LoadResult result)
    {
        Assert.False(result.Success);
        Assert.Null(result.Document);
        Assert.NotEmpty(result.Diagnostics);
        Assert.All(result.Diagnostics, d => { Assert.False(string.IsNullOrWhiteSpace(d.Code)); Assert.False(string.IsNullOrWhiteSpace(d.Message)); });
    }

    internal static void Valid(string json) => Accepted(Load(Encoding.UTF8.GetBytes(json)));

    internal static void Invalid(string json) => Rejected(Load(Encoding.UTF8.GetBytes(json)));

    internal static LoadResult Load(byte[] bytes, CancellationToken cancellationToken = default) =>
        PresentationLoader.Load(bytes, cancellationToken);
}