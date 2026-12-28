namespace Intuvis.Core;

// Session coordinates are independent of the immutable lesson and of renderer transitions.
public sealed class PresentationSession
{
    public PresentationSession(PresentationDocument document)
    {
        Document = document ?? throw new ArgumentNullException(nameof(document));
        if (Document.Slides.IsDefaultOrEmpty || Document.Slides.Any(slide => slide.Steps.IsDefaultOrEmpty))
            throw new ArgumentException("A presentation must contain slides and resolved steps.", nameof(document));
    }

    public PresentationDocument Document { get; }
    public int SlideIndex { get; private set; }
    public int StepIndex { get; private set; }
    public bool CanMoveNext => StepIndex + 1 < Document.Slides[SlideIndex].Steps.Length || SlideIndex + 1 < Document.Slides.Length;
    public bool CanMovePrevious => StepIndex > 0 || SlideIndex > 0;
    public ResolvedState Current => new(Document.Slides[SlideIndex], Document.Slides[SlideIndex].Steps[StepIndex], SlideIndex, StepIndex);

    public bool MoveNext()
    {
        if (!CanMoveNext) return false;
        if (StepIndex + 1 < Document.Slides[SlideIndex].Steps.Length) StepIndex++;
        else { SlideIndex++; StepIndex = 0; }
        return true;
    }

    public bool MovePrevious()
    {
        if (!CanMovePrevious) return false;
        if (StepIndex > 0) StepIndex--;
        else { SlideIndex--; StepIndex = Document.Slides[SlideIndex].Steps.Length - 1; }
        return true;
    }

    public bool MoveTo(int slideIndex, int stepIndex)
    {
        if ((uint)slideIndex >= (uint)Document.Slides.Length ||
            (uint)stepIndex >= (uint)Document.Slides[slideIndex].Steps.Length ||
            (slideIndex, stepIndex) == (SlideIndex, StepIndex))
            return false;

        SlideIndex = slideIndex;
        StepIndex = stepIndex;
        return true;
    }

    public bool Restart() => MoveTo(0, 0);
}

public sealed record ResolvedState(Slide Slide, Step Step, int SlideIndex, int StepIndex)
{
    public bool IsVisible(string id) => Step.VisibleElementIds.Contains(id, StringComparer.Ordinal);

    // Missing overrides always resolve to the authored baseline, not the prior frame.
    public Bounds GetNodeBounds(string diagramId, string nodeId)
    {
        var diagram = Slide.Elements.OfType<DiagramElement>().FirstOrDefault(d => d.Id == diagramId)
            ?? throw new ArgumentException("Unknown diagram.", nameof(diagramId));
        var node = diagram.Nodes.FirstOrDefault(n => n.Id == nodeId)
            ?? throw new ArgumentException("Unknown node.", nameof(nodeId));
        var position = Step.NodePositions.FirstOrDefault(p => p.ElementId == diagramId && p.NodeId == nodeId);
        return position is null ? node.Bounds : node.Bounds with { X = position.X, Y = position.Y };
    }
}

