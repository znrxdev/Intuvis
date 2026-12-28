using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using AvaloniaEdit;
using AvaloniaEdit.Document;
using AvaloniaEdit.Rendering;
using AvaloniaEdit.TextMate;
using TextMateSharp.Grammars;
using Intuvis.Core;
using Intuvis.Desktop.Visual;

namespace Intuvis.Desktop.Rendering;

// Input is immutable data; no compilation, execution, arbitrary grammar or theme loading.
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
            FontSize = 15,
            IsReadOnly = true,
            ShowLineNumbers = true,
            WordWrap = false,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Text = element.Source,
            Background = PlayerTheme.CodeSurface,
            Foreground = PlayerTheme.Text,
        };
        _editor.Height = Math.Clamp(_editor.LineCount * 24 + 18, 112, 420);
        _marker = new LineMarker(emphasis.Select(item => item.Lines), previous?.Select(item => item.Lines));
        _editor.TextArea.TextView.BackgroundRenderers.Add(_marker);

        if (element.Language == CodeLanguage.CSharp)
        {
            var options = new RegistryOptions(ThemeName.DarkPlus);
            var installation = _editor.InstallTextMate(options);
            _grammar = installation;
            try { installation.SetGrammar(options.GetScopeByLanguageId(options.GetLanguageByExtension(".cs").Id)); }
            catch { installation.Dispose(); throw; }
        }

        var stack = new StackPanel { Spacing = 10 };
        stack.Children.Add(new TextBlock
        {
            Text = element.Language == CodeLanguage.CSharp ? "C#  •  Read-only example (not executed)" : "Text  •  Read-only example",
            FontSize = 13, Foreground = PlayerTheme.Muted, TextWrapping = TextWrapping.Wrap
        });
        stack.Children.Add(_editor);
        foreach (var annotation in element.Annotations)
        {
            var category = annotation.Category switch
            {
                AnnotationCategory.CompilerExample => "Illustrative compiler error",
                AnnotationCategory.RuntimeExample => "Illustrative runtime exception",
                _ => "Note"
            };
            var lines = annotation.Lines.Start == annotation.Lines.End ? $"Line {annotation.Lines.Start}" :
                $"Lines {annotation.Lines.Start}–{annotation.Lines.End}";
            var identifier = annotation.Identifier is null ? "" : $" • {annotation.Identifier}";
            stack.Children.Add(new TextBlock
            {
                Text = $"{lines} • {category}{identifier}\n{annotation.Message}",
                TextWrapping = TextWrapping.Wrap, FontSize = 14,
                Foreground = annotation.Category == AnnotationCategory.Note ? PlayerTheme.Text : PlayerTheme.Warning
            });
        }
        Child = stack;
        Padding = new Thickness(14);
        CornerRadius = new CornerRadius(8);
        Background = PlayerTheme.Surface;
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
        private readonly int[] _markedLines;
        public bool HasChange => !_target.SetEquals(_previous);
        public double Progress { get; set; } = 1;

        public LineMarker(IEnumerable<LineRange> ranges, IEnumerable<LineRange>? previous)
        {
            _target = Expand(ranges);
            _previous = previous is null ? _target : Expand(previous);
            _markedLines = _target.Concat(_previous).Distinct().ToArray();
        }

        private static HashSet<int> Expand(IEnumerable<LineRange> ranges) =>
            ranges.SelectMany(r => Enumerable.Range(r.Start, r.End - r.Start + 1)).ToHashSet();
        public KnownLayer Layer => KnownLayer.Background;

        public void Draw(TextView view, DrawingContext drawing)
        {
            if (!view.VisualLinesValid || view.Document is null) return;
            foreach (int index in _markedLines)
            {
                if (view.GetVisualLine(index) is null) continue;
                var amount = (_target.Contains(index), _previous.Contains(index)) switch
                {
                    (true, true) => 1,
                    (true, false) => Progress,
                    _ => 1 - Progress
                };
                if (amount <= 0) continue;
                var highlight = new SolidColorBrush(Color.FromArgb((byte)Math.Round(70 * amount), 54, 160, 224));
                var line = view.Document.GetLineByNumber(index);
                if (line.Length == 0)
                {
                    var visual = view.GetVisualLine(index);
                    if (visual is not null)
                        drawing.DrawRectangle(highlight, null, new Rect(0, visual.VisualTop - view.ScrollOffset.Y,
                            view.Bounds.Width, visual.Height));
                    continue;
                }
                foreach (var rect in BackgroundGeometryBuilder.GetRectsForSegment(view, new SimpleSegment(line.Offset, line.Length)))
                    drawing.DrawRectangle(highlight, null, new Rect(0, rect.Y, view.Bounds.Width, rect.Height));
            }
        }
    }
}



