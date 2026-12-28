using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using AvaloniaEdit;
using AvaloniaEdit.Rendering;
using AvaloniaEdit.TextMate;
using Intuvis.Core;
using Intuvis.Desktop.Visual;

namespace Intuvis.Desktop.Rendering;

// Immutable lesson data, rendered as selectable text. No compilation or execution.
internal sealed class CodeView : Border, IDisposable
{
    private readonly TextEditor _editor;
    private readonly LineMarker _marker;
    private readonly IDisposable? _grammar;

    public CodeView(CodeElement element, IEnumerable<CodeEmphasis> emphasis, IEnumerable<CodeEmphasis>? previous = null)
    {
        _editor = new TextEditor
        {
            FontFamily = PlayerTheme.CodeFont,
            FontSize = PlayerTheme.CodeSize,
            IsReadOnly = true,
            ShowLineNumbers = true,
            LineNumbersForeground = PlayerTheme.TextMuted,
            LineNumbersMargin = new Thickness(12, 0, 12, 0),
            WordWrap = false,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Text = element.Source,
            Background = PlayerTheme.CodeSurface,
            Foreground = PlayerTheme.Text,
            Padding = new Thickness(0, 8, 12, 8)
        };
        _editor.Options.LineHeightFactor = 1.24;
        _editor.Options.HighlightCurrentLine = false; // The authored emphasis is the only active line.
        _editor.TextArea.SelectionBrush = PlayerTheme.AccentSurface;
        _editor.TextArea.SelectionForeground = PlayerTheme.Text;
        _editor.TextArea.CaretBrush = PlayerTheme.Accent;
        _editor.Height = Math.Clamp(_editor.LineCount * 24 + 22, 100, 420);

        _marker = new LineMarker(emphasis.Select(item => item.Lines), previous?.Select(item => item.Lines), element.Annotations);
        _editor.TextArea.TextView.BackgroundRenderers.Add(_marker);

        if (element.Language == CodeLanguage.CSharp)
        {
            var theme = new ObsidianCodeTheme();
            var installation = _editor.InstallTextMate(theme);
            _grammar = installation;
            try { installation.SetGrammar(theme.CSharpScope); }
            catch { installation.Dispose(); throw; }
        }

        var stack = new StackPanel();
        stack.Children.Add(CreateHeader(element));
        stack.Children.Add(_editor);
        if (!element.Annotations.IsEmpty)
        {
            var annotations = new StackPanel { Spacing = PlayerTheme.SpacingMd };
            foreach (var annotation in element.Annotations)
                annotations.Children.Add(CreateAnnotation(annotation));
            stack.Children.Add(new Border
            {
                Background = PlayerTheme.Surface,
                BorderBrush = PlayerTheme.BorderSubtle,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(PlayerTheme.SpacingMd, PlayerTheme.SpacingMd),
                Child = annotations
            });
        }
        Child = stack;
        ClipToBounds = true;
        CornerRadius = new CornerRadius(PlayerTheme.CornerRadius);
        BorderThickness = new Thickness(1);
        BorderBrush = PlayerTheme.BorderSubtle;
        Background = PlayerTheme.CodeSurface;
    }

    private static Control CreateHeader(CodeElement element)
    {
        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = PlayerTheme.SpacingSm };
        header.Children.Add(new TextBlock
        {
            Text = element.Language == CodeLanguage.CSharp ? "C#  /  CODE EXAMPLE" : "TEXT EXAMPLE",
            Foreground = PlayerTheme.TextSecondary, FontWeight = FontWeight.SemiBold,
            FontSize = PlayerTheme.MetadataSize, VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = TextWrapping.Wrap
        });
        var state = new TextBlock
        {
            Text = "Read-only / Not executed", Foreground = PlayerTheme.TextMuted,
            FontSize = PlayerTheme.MetadataSize, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap, MaxWidth = 152
        };
        ToolTip.SetTip(state, "An authored educational example; Intuvis does not execute it.");
        Grid.SetColumn(state, 1);
        header.Children.Add(state);
        return new Border
        {
            Background = PlayerTheme.SurfaceElevated,
            BorderBrush = PlayerTheme.BorderSubtle, BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(PlayerTheme.SpacingMd, PlayerTheme.SpacingSm),
            Child = header
        };
    }

    private static IBrush AnnotationBrush(AnnotationCategory category) => category switch
    {
        AnnotationCategory.CompilerExample => PlayerTheme.Error,
        AnnotationCategory.RuntimeExample => PlayerTheme.Warning,
        _ => PlayerTheme.Information
    };

    private static Control CreateAnnotation(Annotation annotation)
    {
        var category = annotation.Category switch
        {
            AnnotationCategory.CompilerExample => "Authored compiler error",
            AnnotationCategory.RuntimeExample => "Authored runtime exception",
            _ => "Note"
        };
        var lineLabel = annotation.Lines.Start == annotation.Lines.End
            ? $"Line {annotation.Lines.Start}" : $"Lines {annotation.Lines.Start}-{annotation.Lines.End}";
        var caption = $"{lineLabel}  /  {category}";
        var accent = AnnotationBrush(annotation.Category);
        var detail = new StackPanel { Spacing = PlayerTheme.SpacingXs };
        detail.Children.Add(new TextBlock
        {
            Text = caption, Foreground = accent, FontSize = PlayerTheme.MetadataSize,
            FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap
        });
        if (annotation.Identifier is not null)
            detail.Children.Add(new SelectableTextBlock
            {
                Text = annotation.Identifier, FontFamily = PlayerTheme.CodeFont,
                FontSize = PlayerTheme.ControlSize, Foreground = PlayerTheme.Text,
                TextWrapping = TextWrapping.Wrap
            });
        detail.Children.Add(new SelectableTextBlock
        {
            Text = annotation.Message, FontSize = PlayerTheme.ControlSize,
            Foreground = PlayerTheme.Text, TextWrapping = TextWrapping.Wrap
        });
        return new Border
        {
            BorderBrush = accent, BorderThickness = new Thickness(2, 0, 0, 0),
            Padding = new Thickness(PlayerTheme.SpacingMd, 2, 0, 2),
            Child = detail
        };
    }

    public bool HasEmphasisChange => _marker.HasChange;

    public void SetProgress(double progress)
    {
        _marker.Progress = Math.Clamp(progress, 0, 1);
        _editor.TextArea.TextView.InvalidateLayer(KnownLayer.Background);
    }

    public void Dispose()
    {
        _editor.TextArea.TextView.BackgroundRenderers.Remove(_marker);
        _grammar?.Dispose();
    }

    private sealed class LineMarker : IBackgroundRenderer
    {
        private readonly HashSet<int> _target;
        private readonly HashSet<int> _previous;
        private readonly Dictionary<int, AnnotationCategory> _annotations;
        private readonly Color _accent = ((ISolidColorBrush)PlayerTheme.Accent).Color;
        public bool HasChange => !_target.SetEquals(_previous);
        public double Progress { get; set; } = 1;
        public KnownLayer Layer => KnownLayer.Background;

        public LineMarker(IEnumerable<LineRange> ranges, IEnumerable<LineRange>? previous,
            IEnumerable<Annotation> annotations)
        {
            _target = Expand(ranges);
            _previous = previous is null ? _target : Expand(previous);
            _annotations = new Dictionary<int, AnnotationCategory>();
            foreach (var annotation in annotations)
                foreach (int line in Enumerable.Range(annotation.Lines.Start, annotation.Lines.End - annotation.Lines.Start + 1))
                    // Prefer a semantic example marker if multiple annotations share a line.
                    if (!_annotations.TryGetValue(line, out var existing) || annotation.Category > existing)
                        _annotations[line] = annotation.Category;
        }

        private static HashSet<int> Expand(IEnumerable<LineRange> ranges) =>
            ranges.SelectMany(r => Enumerable.Range(r.Start, r.End - r.Start + 1)).ToHashSet();

        public void Draw(TextView view, DrawingContext drawing)
        {
            if (!view.VisualLinesValid || view.Document is null) return;
            // Geometry is recomputed for rendered lines only, so markers stay attached
            // to source lines when the editor scrolls, resizes or changes step.
            foreach (var visual in view.VisualLines)
            {
                int index = visual.FirstDocumentLine.LineNumber;
                var y = visual.VisualTop - view.ScrollOffset.Y;
                var amount = (_target.Contains(index), _previous.Contains(index)) switch
                {
                    (true, true) => 1,
                    (true, false) => Progress,
                    (false, true) => 1 - Progress,
                    _ => 0
                };
                if (amount > 0)
                {
                    var fill = new SolidColorBrush(Color.FromArgb((byte)Math.Round(38 * amount), _accent.R, _accent.G, _accent.B));
                    var rail = new SolidColorBrush(Color.FromArgb((byte)Math.Round(255 * amount), _accent.R, _accent.G, _accent.B));
                    drawing.DrawRectangle(fill, null, new Rect(0, y, view.Bounds.Width, visual.Height));
                    drawing.DrawRectangle(rail, null, new Rect(0, y, 3, visual.Height));
                }
                // This short semantic rail corresponds to the equally labeled annotation below.
                if (_annotations.TryGetValue(index, out var category))
                    drawing.DrawRectangle(AnnotationBrush(category), null, new Rect(5, y + visual.Height * .25, 2, visual.Height * .5));
            }
        }
    }
}


