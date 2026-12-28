using System.Text;
using Xunit;

namespace Intuvis.Core.Tests;

public sealed class SessionTests
{
    [Fact]
    public void NavigatesDefaultStepsAcrossSlidesAndRespectsBounds()
    {
        var result = ParserTests.Load(Encoding.UTF8.GetBytes(DocumentCorpus.TextDeck(3, 2)));
        Assert.True(result.Success);
        var session = new PresentationSession(result.Document!);
        Assert.Equal(0, session.SlideIndex);
        Assert.Equal(0, session.StepIndex);
        Assert.False(session.CanMovePrevious);
        Assert.False(session.MovePrevious());
        Assert.True(session.CanMoveNext);
        Assert.True(session.Current.IsVisible("e0"));
        Assert.True(session.Current.IsVisible("e1"));
        Assert.True(session.MoveNext());
        Assert.Equal(1, session.SlideIndex);
        Assert.Equal(0, session.StepIndex);
        Assert.True(session.MoveNext());
        Assert.Equal(2, session.SlideIndex);
        Assert.False(session.CanMoveNext);
        Assert.False(session.MoveNext());
        Assert.True(session.MovePrevious());
        Assert.Equal(1, session.SlideIndex);
        Assert.True(session.Restart());
        Assert.Equal(0, session.SlideIndex);
        Assert.Equal(0, session.StepIndex);
        Assert.False(session.Restart());
    }

    [Fact]
    public void RejectingAnotherDocumentCannotMutateAnExistingSession()
    {
        var original = ParserTests.Load(Encoding.UTF8.GetBytes(DocumentCorpus.TextDeck(2, 1)));
        var session = new PresentationSession(original.Document!);
        Assert.True(session.MoveNext());
        var invalid = ParserTests.Load(Encoding.UTF8.GetBytes("{"));
        Assert.False(invalid.Success);
        Assert.Equal(1, session.SlideIndex);
        Assert.Equal(0, session.StepIndex);
        Assert.True(session.Current.IsVisible("e0"));
    }
}