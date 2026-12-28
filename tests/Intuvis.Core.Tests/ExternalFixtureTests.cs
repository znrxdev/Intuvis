using Xunit;

namespace Intuvis.Core.Tests;

public sealed class ExternalFixtureTests
{
    [Fact]
    public void EveryExternalValidFixtureLoads()
    {
        var paths = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory,"fixtures","valid"),"*.json");
        Assert.NotEmpty(paths);
        foreach(var path in paths)
        {
            var result=ParserTests.Load(File.ReadAllBytes(path));
            Assert.True(result.Success, $"{Path.GetFileName(path)}: {string.Join("; ",result.Diagnostics.Select(d=>$"{d.Code} {d.Path} {d.Message}"))}");
        }
    }

    [Fact]
    public void EveryExternalInvalidFixtureIsRejected()
    {
        var paths = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory,"fixtures","invalid"),"*.json");
        Assert.NotEmpty(paths);
        foreach(var path in paths)
        {
            var result=ParserTests.Load(File.ReadAllBytes(path));
            Assert.False(result.Success,Path.GetFileName(path));
            Assert.Null(result.Document);
            Assert.NotEmpty(result.Diagnostics);
        }
    }

    [Theory]
    [InlineData("enumerators.json")]
    [InlineData("water-cycle.json")]
    public void RealEducationalExamplesLoadAndNavigateBothDirections(string file)
    {
        var result=ParserTests.Load(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"samples",file)));
        Assert.True(result.Success,$"{file}: {string.Join("; ",result.Diagnostics.Select(d=>$"{d.Code} {d.Path} {d.Message}"))}");
        var document=Assert.IsType<PresentationDocument>(result.Document);
        var session=new PresentationSession(document);
        var seen=new List<ResolvedState>{session.Current};
        int expectedFrames=document.Slides.Sum(s=>s.Steps.Length);
        while(session.MoveNext())
        {
            Assert.True(seen.Count<expectedFrames,"Navigation did not terminate.");
            seen.Add(session.Current);
        }
        Assert.Equal(expectedFrames,seen.Count);
        for(int i=seen.Count-2;i>=0;i--)
        {
            Assert.True(session.MovePrevious());
            Assert.Equal(seen[i],session.Current);
        }
        Assert.False(session.MovePrevious());
        Assert.False(session.Restart());
    }

    [Fact]
    public void EnumeratorTraceRestoresAuthoredPositionAndStateOnDirectJumps()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "samples", "enumerators.json");
        var loaded = ParserTests.Load(File.ReadAllBytes(path));
        Assert.True(loaded.Success);
        var document = Assert.IsType<PresentationDocument>(loaded.Document);
        var session = new PresentationSession(document);
        int trace = Array.FindIndex(document.Slides.ToArray(), slide => slide.Id == "trace");
        var nodeIds = new[] { "before", "item-1", "item-2", "item-3", "after" };
        var stateIds = new[] { "before-state", "first-state", "second-state", "third-state", "end-state" };
        var advance = new[] { "Not called", "true", "true", "true", "false" };
        var currentValues = new[] { "Undefined", "10", "20", "30", "Undefined" };

        foreach (int step in new[] { 4, 2, 0, 3, 1 })
        {
            Assert.True(session.MoveTo(trace, step));
            var current = session.Current;
            var cursor = current.GetNodeBounds("collection", "cursor");
            var position = current.GetNodeBounds("collection", nodeIds[step]);
            Assert.Equal(position.X * 2 + position.Width, cursor.X * 2 + cursor.Width);
            Assert.True(cursor.Y + cursor.Height < position.Y);
            Assert.Contains(new NodeEmphasis("collection", nodeIds[step]), current.Step.Emphasis);
            Assert.Contains(new NodeEmphasis("collection", "cursor"), current.Step.Emphasis);
            var authored = Assert.Single(current.Slide.Elements.OfType<TextElement>(),
                element => stateIds.Contains(element.Id) && current.IsVisible(element.Id));
            Assert.Equal(stateIds[step], authored.Id);
            Assert.EndsWith($"MoveNext(): {advance[step]}\nCurrent: {currentValues[step]}", authored.Text);
        }
    }
}
