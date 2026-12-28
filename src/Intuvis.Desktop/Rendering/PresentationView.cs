using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Intuvis.Core;

namespace Intuvis.Desktop.Rendering;

// Stage 1 renders one trusted state. Later stages extend this seam with composition and motion.
internal sealed class PresentationView : IDisposable
{
    private readonly List<IDisposable> _resources = [];
    public Control Content { get; }

    public PresentationView(ResolvedState state)
    {
        var stack = new StackPanel { Spacing = 18 };
        try
        {
            foreach (var element in state.Slide.Elements.Where(e => state.IsVisible(e.Id)))
                stack.Children.Add(CreateElement(element, state));
            Content = stack;
        }
        catch { Dispose(); throw; }
    }

    private Control CreateElement(PresentationElement element, ResolvedState state) => element switch
    {
        TextElement text => new TextBlock
        {
            Text = text.Text, TextWrapping = TextWrapping.Wrap,
            FontSize = text.Role == TextRole.Heading ? 26 : text.Role == TextRole.Caption ? 14 : 18,
            FontWeight = text.Role == TextRole.Heading ? FontWeight.SemiBold : FontWeight.Normal
        },
        CodeElement code => CreateCode(code, state),
        DiagramElement => new TextBlock { Text = "Diagram rendering is pending in this development slice.", TextWrapping = TextWrapping.Wrap },
        _ => throw new InvalidOperationException("Unsupported validated element.")
    };

    private Control CreateCode(CodeElement code, ResolvedState state)
    {
        var view = new CodeView(code, state.Step.Emphasis.OfType<CodeEmphasis>().Where(e => e.ElementId == code.Id));
        _resources.Add(view);
        return view;
    }

    public void Dispose()
    {
        foreach (var resource in _resources) resource.Dispose();
        _resources.Clear();
    }
}

