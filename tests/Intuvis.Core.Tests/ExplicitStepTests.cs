using System.Text;
using System.Text.Json.Nodes;
using Xunit;

namespace Intuvis.Core.Tests;

public sealed class ExplicitStepTests
{
    private const string Steps = """
        [{"id":"first","visibleElementIds":[],"emphasis":[]},
         {"id":"second","visibleElementIds":["source"],"emphasis":[{"elementId":"source","lines":{"start":1,"end":2}}]}]
        """;

    private static JsonObject Deck()
    {
        var root = JsonNode.Parse(DocumentCorpus.Code)!.AsObject();
        root["slides"]![0]!["steps"] = JsonNode.Parse(Steps);
        return root;
    }

    [Fact]
    public void UsesFirstAndLastStepsWhenCrossingSlideBoundaries()
    {
        var root = Deck();
        root["slides"]!.AsArray().Add(DocumentCorpus.Slide(DocumentCorpus.Fresh()).DeepClone().AsObject());
        root["slides"]![1]!["id"] = "second-slide";
        var result = ParserTests.Load(Encoding.UTF8.GetBytes(root.ToJsonString()));
        Assert.True(result.Success);
        var session = new PresentationSession(result.Document!);
        Assert.False(session.Current.IsVisible("source"));
        Assert.Empty(session.Current.Step.Emphasis);
        Assert.True(session.MoveNext());
        Assert.Equal(1, session.StepIndex);
        Assert.True(session.Current.IsVisible("source"));
        Assert.Equal(new CodeEmphasis("source", new LineRange(1, 2)), Assert.Single(session.Current.Step.Emphasis));
        Assert.True(session.MoveNext());
        Assert.Equal(1, session.SlideIndex);
        Assert.Equal(0, session.StepIndex);
        Assert.True(session.MovePrevious());
        Assert.Equal(0, session.SlideIndex);
        Assert.Equal(1, session.StepIndex);
        Assert.True(session.Current.IsVisible("source"));
        Assert.True(session.MovePrevious());
        Assert.False(session.Current.IsVisible("source"));
        Assert.False(session.CanMovePrevious);
    }

    [Fact]
    public void DirectSelectionResolvesAnExactStepRegardlessOfNavigationHistory()
    {
        var root = Deck();
        var second = Deck()["slides"]![0]!.DeepClone();
        second["id"] = "second-slide";
        root["slides"]!.AsArray().Add(second);
        var document = ParserTests.Load(Encoding.UTF8.GetBytes(root.ToJsonString())).Document!;
        var session = new PresentationSession(document);
        var sequential = new PresentationSession(document);
        while (sequential.MoveNext()) { }

        Assert.True(session.MoveTo(1, 1));
        Assert.Equal(sequential.Current, session.Current);
        Assert.True(session.MoveTo(0, 0));
        Assert.Empty(session.Current.Step.Emphasis);
        Assert.False(session.Current.IsVisible("source"));
        Assert.True(session.MoveTo(1, 0));
        Assert.False(session.Current.IsVisible("source"));
        Assert.True(session.MovePrevious());
        Assert.True(session.Current.IsVisible("source"));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(1, 0)]
    [InlineData(0, -1)]
    [InlineData(0, 2)]
    [InlineData(0, 1)]
    public void OutOfRangeAndUnchangedDirectTargetsLeaveTheSelectionIntact(int slide, int step)
    {
        var result = ParserTests.Load(Encoding.UTF8.GetBytes(Deck().ToJsonString()));
        var session = new PresentationSession(result.Document!);
        Assert.True(session.MoveNext());
        var previous = session.Current;
        Assert.False(session.MoveTo(slide, step));
        Assert.Equal(previous, session.Current);
    }

    [Theory]
    [InlineData("\"source\"", "\"missing\"")]
    [InlineData("\"visibleElementIds\":[\"source\"]", "\"visibleElementIds\":[\"source\",\"source\"]")]
    [InlineData("\"id\":\"second\"", "\"id\":\"first\"")]
    [InlineData("\"visibleElementIds\":[\"source\"]", "\"visibleElementIds\":[]")]
    [InlineData("\"start\":1,\"end\":2", "\"start\":2,\"end\":5")]
    public void RejectsInvalidStepReferenceAndRange(string from, string to)
    {
        var root = JsonNode.Parse(DocumentCorpus.Code)!.AsObject();
        root["slides"]![0]!["steps"] = JsonNode.Parse(Steps.Replace(from, to));
        ParserTests.Invalid(root.ToJsonString());
    }

    [Theory]
    [InlineData(100, true)]
    [InlineData(101, false)]
    [InlineData(0, false)]
    public void AppliesExplicitStepCount(int count, bool expected)
    {
        var root = DocumentCorpus.Fresh();
        DocumentCorpus.Slide(root)["steps"] = MakeSteps(count);
        Assert.Equal(expected, ParserTests.Load(Encoding.UTF8.GetBytes(root.ToJsonString())).Success);
    }

    [Fact]
    public void AppliesAggregateExplicitStepCount()
    {
        var root = JsonNode.Parse(DocumentCorpus.TextDeck(20, 1))!.AsObject();
        foreach (var slide in DocumentCorpus.Slides(root))
            slide!["steps"] = MakeSteps(100);
        ParserTests.Valid(root.ToJsonString());
        var last = DocumentCorpus.Slide(DocumentCorpus.Fresh()).DeepClone();
        last["id"] = "extra";
        last["steps"] = MakeSteps(1);
        DocumentCorpus.Slides(root).Add(last);
        ParserTests.Invalid(root.ToJsonString());
    }

    private static JsonArray MakeSteps(int count) => new(
        Enumerable.Range(0, count).Select(i => (JsonNode)new JsonObject
        {
            ["id"] = $"p{i}",
            ["visibleElementIds"] = new JsonArray(),
            ["emphasis"] = new JsonArray()
        }).ToArray());
}
