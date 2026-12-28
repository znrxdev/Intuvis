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
}