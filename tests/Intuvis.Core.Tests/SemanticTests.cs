using System.Text;
using System.Text.Json.Nodes;
using Xunit;

namespace Intuvis.Core.Tests;

public sealed class SemanticTests
{
    [Fact]
    public void RejectsEmptySlidesAndElements()
    {
        ParserTests.Invalid(DocumentCorpus.Mutate(d => DocumentCorpus.Slides(d).Clear()));
        ParserTests.Invalid(DocumentCorpus.Mutate(d => DocumentCorpus.Elements(d).Clear()));
    }

    [Fact]
    public void RequiresScopedUniqueIdsButPermitsReuseAcrossSlides()
    {
        ParserTests.Invalid(DocumentCorpus.Mutate(d => DocumentCorpus.Slides(d).Add(DocumentCorpus.Slide(d).DeepClone())));
        ParserTests.Invalid(DocumentCorpus.Mutate(d => DocumentCorpus.Elements(d).Add(DocumentCorpus.Element(d).DeepClone())));
        ParserTests.Valid(DocumentCorpus.TextDeck(2, 1));
    }

    [Theory]
    [InlineData(100, 1, true)]
    [InlineData(101, 1, false)]
    [InlineData(1, 100, true)]
    [InlineData(1, 101, false)]
    [InlineData(20, 100, true)]
    [InlineData(21, 100, false)]
    public void ChecksSlideAndElementBudgets(int slides, int elements, bool expected)
    {
        var result = ParserTests.Load(Encoding.UTF8.GetBytes(DocumentCorpus.TextDeck(slides, elements)));
        Assert.Equal(expected, result.Success);
    }

    [Fact]
    public void AllowsNormalizedLineFourAndRejectsLineFive()
    {
        ParserTests.Valid(DocumentCorpus.Code);
        ParserTests.Invalid(DocumentCorpus.Code.Replace("\"start\":4,\"end\":4", "\"start\":5,\"end\":5"));
        ParserTests.Invalid(DocumentCorpus.Code.Replace("\"start\":4,\"end\":4", "\"start\":3,\"end\":2"));
        ParserTests.Invalid(DocumentCorpus.Code.Replace("\"start\":4,\"end\":4", "\"start\":0,\"end\":1"));
    }

    [Theory]
    [InlineData("1.0", true)]
    [InlineData("1e0", true)]
    [InlineData("1.000000000000000000000000000000000001", false)]
    [InlineData("1e-99999999", false)]
    [InlineData("2147483648", false)]
    public void ChecksExactAnnotationLineIntegers(string number, bool expected)
    {
        var changed = DocumentCorpus.Code.Replace("\"start\":4,\"end\":4", "\"start\":" + number + ",\"end\":4");
        Assert.Equal(expected, ParserTests.Load(Encoding.UTF8.GetBytes(changed)).Success);
    }

    [Fact]
    public void CountsCodePointPerLogicalLine()
    {
        var root = JsonNode.Parse(DocumentCorpus.Code)!.AsObject();
        var element = root["slides"]![0]!["elements"]![0]!;
        element["annotations"] = new JsonArray();
        element["source"] = string.Concat(Enumerable.Repeat("😀", 1000));
        ParserTests.Valid(root.ToJsonString());
        element["source"] = string.Concat(Enumerable.Repeat("😀", 1001));
        ParserTests.Invalid(root.ToJsonString());
        element["source"] = string.Join("\r\n", Enumerable.Repeat("x", 1000));
        ParserTests.Valid(root.ToJsonString());
        element["source"] = element["source"]!.GetValue<string>() + "\r";
        ParserTests.Invalid(root.ToJsonString());
    }

    [Fact]
    public void RejectsDiagnosticExplosionAndKeepsUsefulPaths()
    {
        var document = JsonNode.Parse(DocumentCorpus.TextDeck(5, 100))!;
        foreach (var slide in document["slides"]!.AsArray())
            foreach (var element in slide!["elements"]!.AsArray())
                element!["id"] = "!";
        var result = ParserTests.Load(Encoding.UTF8.GetBytes(document.ToJsonString()));
        Assert.False(result.Success);
        Assert.NotEmpty(result.Diagnostics);
        Assert.InRange(result.Diagnostics.Length, 1, 101);
        Assert.Contains(result.Diagnostics, d => !string.IsNullOrEmpty(d.Path));
    }

    [Fact]
    public void HonorsPreCancelledImport()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Assert.ThrowsAny<OperationCanceledException>(() => ParserTests.Load(Encoding.UTF8.GetBytes(DocumentCorpus.Minimal), cancellation.Token));
    }
}