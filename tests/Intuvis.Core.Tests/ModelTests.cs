using System.Text;
using Xunit;

namespace Intuvis.Core.Tests;

public sealed class ModelTests
{
    [Fact]
    public void ProjectsDefaultLayoutAndCompleteVisibility()
    {
        var result = ParserTests.Load(Encoding.UTF8.GetBytes(DocumentCorpus.TextDeck(1, 2)));
        Assert.True(result.Success);
        var document = Assert.IsType<PresentationDocument>(result.Document);
        Assert.Equal(1, document.SchemaVersion);
        var slide = Assert.Single(document.Slides);
        var stack = Assert.IsType<StackLayout>(slide.Layout);
        Assert.Equal(new[] { "e0", "e1" }, stack.Children.Cast<ElementLayout>().Select(e => e.ElementId));
        var step = Assert.Single(slide.Steps);
        Assert.Equal(new[] { "e0", "e1" }, step.VisibleElementIds);
        Assert.Empty(step.Emphasis);
        Assert.Empty(step.NodePositions);
        Assert.All(slide.Elements, element => Assert.IsType<TextElement>(element));
    }

    [Fact]
    public void ConstructsNormalizedCodeAndPreservesAuthoredAnnotation()
    {
        var result = ParserTests.Load(Encoding.UTF8.GetBytes(DocumentCorpus.Code));
        Assert.True(result.Success);
        var slide = Assert.Single(result.Document!.Slides);
        var code = Assert.IsType<CodeElement>(Assert.Single(slide.Elements));
        Assert.Equal(CodeLanguage.CSharp, code.Language);
        Assert.Equal("a\nb\nc\n", code.Source);
        var annotation = Assert.Single(code.Annotations);
        Assert.Equal(new LineRange(4, 4), annotation.Lines);
        Assert.Equal(AnnotationCategory.Note, annotation.Category);
        Assert.Equal("Final empty line", annotation.Message);
    }

    [Fact]
    public void DiagnosticsIdentifyAPreciseFieldWithoutReturningDocument()
    {
        var result = ParserTests.Load(Encoding.UTF8.GetBytes(DocumentCorpus.Minimal.Replace("\"kind\":\"text\"", "\"kind\":\"text\",\"bogus\":1")));
        Assert.False(result.Success);
        Assert.Null(result.Document);
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal("DOC_UNKNOWN_PROPERTY", diagnostic.Code);
        Assert.Contains("slides", diagnostic.Path);
        Assert.Contains("bogus", diagnostic.Path);
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
    }

    [Fact]
    public void SchemaVersionErrorsRemainDistinguishableFromJsonSyntaxErrors()
    {
        var syntax = ParserTests.Load(Encoding.UTF8.GetBytes("{\n  \"a\":"));
        Assert.Contains(syntax.Diagnostics, d => d.Code == "DOC_INVALID_JSON");
        var unsupported = ParserTests.Load(Encoding.UTF8.GetBytes(DocumentCorpus.Minimal.Replace("\"schemaVersion\":1", "\"schemaVersion\":2")));
        Assert.Contains(unsupported.Diagnostics, d => d.Code == "DOC_UNSUPPORTED_VERSION");
        Assert.Null(syntax.Document);
        Assert.Null(unsupported.Document);
    }
}