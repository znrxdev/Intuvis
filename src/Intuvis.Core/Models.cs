using System.Collections.Immutable;

namespace Intuvis.Core;

public sealed record PresentationDocument(int SchemaVersion, string Title, ImmutableArray<Slide> Slides);
public sealed record Slide(string Id, string Title, ImmutableArray<PresentationElement> Elements, LayoutNode Layout, ImmutableArray<Step> Steps);

public abstract record PresentationElement(string Id);
public sealed record TextElement(string Id, TextRole Role, string Text) : PresentationElement(Id);
public sealed record CodeElement(string Id, CodeLanguage Language, string Source, ImmutableArray<Annotation> Annotations) : PresentationElement(Id);
public sealed record DiagramElement(string Id, Viewport Viewport, ImmutableArray<DiagramNode> Nodes, ImmutableArray<DiagramEdge> Edges) : PresentationElement(Id);
public enum TextRole { Heading, Body, Caption }
public enum CodeLanguage { CSharp, Text }
public enum AnnotationCategory { Note, CompilerExample, RuntimeExample }
public enum SplitRatio { Equal, WideLeft, WideRight }
public sealed record LineRange(int Start, int End);
public sealed record Annotation(LineRange Lines, AnnotationCategory Category, string Message, string? Identifier);
public sealed record Viewport(int Width, int Height);
public sealed record Bounds(int X, int Y, int Width, int Height);
public sealed record DiagramNode(string Id, string Text, Bounds Bounds);
public sealed record DiagramEdge(string Id, string From, string To, string? Label);

public abstract record LayoutNode;
public sealed record ElementLayout(string ElementId) : LayoutNode;
public sealed record StackLayout(ImmutableArray<LayoutNode> Children) : LayoutNode;
public sealed record SplitLayout(LayoutNode Left, LayoutNode Right, SplitRatio Ratio) : LayoutNode;

public sealed record Step(string Id, ImmutableArray<string> VisibleElementIds, ImmutableArray<Emphasis> Emphasis, ImmutableArray<NodePosition> NodePositions);
public abstract record Emphasis(string ElementId);
public sealed record CodeEmphasis(string ElementId, LineRange Lines) : Emphasis(ElementId);
public sealed record NodeEmphasis(string ElementId, string NodeId) : Emphasis(ElementId);
public sealed record NodePosition(string ElementId, string NodeId, int X, int Y);

public enum DiagnosticSeverity { Error }
public sealed record Diagnostic(string Code, string Path, string Message, DiagnosticSeverity Severity = DiagnosticSeverity.Error, long? Line = null, long? BytePosition = null);
public sealed record LoadResult(PresentationDocument? Document, ImmutableArray<Diagnostic> Diagnostics)
{
    public bool Success => Document is not null && Diagnostics.IsEmpty;
}

