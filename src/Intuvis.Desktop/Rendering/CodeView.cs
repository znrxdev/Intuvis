using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input.Platform;
using Avalonia.Layout;
using Avalonia.Media;
using AvaloniaEdit;
using AvaloniaEdit.Editing;
using AvaloniaEdit.Rendering;
using AvaloniaEdit.TextMate;
using Intuvis.Core;
using Intuvis.Desktop.Visual;

namespace Intuvis.Desktop.Rendering;

// Immutable lesson data, rendered as selectable text. No compilation or execution.
internal sealed class CodeView : Border, IDisposable
{
    private const double WrapBelowWidth = 520;
    private readonly TextEditor _editor;
    private readonly LineMarker _marker;
    private readonly MarkerMargin _gutter;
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
            LineNumbersMargin = new Thickness(10, 0, 8, 0),
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Text = element.Source,
            Background = PlayerTheme.CodeSurface,
            Foreground = PlayerTheme.Text,
            Padding = new Thickness(0, 8, 12, 8)
        };
        _editor.Options.LineHeightFactor = 1.24;
        _editor.Options.HighlightCurrentLine = false; // The authored emphasis is the only active line.
        _editor.Options.AllowScrollBelowDocument = false;
        _editor.Options.EnableHyperlinks = false;
        _editor.Options.EnableEmailHyperlinks = false;
        _editor.TextArea.SelectionBrush = PlayerTheme.AccentSurface;
        _editor.TextArea.SelectionForeground = PlayerTheme.Text;
        _editor.TextArea.CaretBrush = PlayerTheme.Accent;
        _editor.Height = Math.Clamp(_editor.LineCount * 26 + 18, 100, 420);
        _editor.TextArea.TextView.VisualLinesChanged += FitEditorHeight;

        var activeLines = emphasis.Select(item => item.Lines).ToArray();
        _marker = new LineMarker(activeLines, previous?.Select(item => item.Lines), element.Annotations);
        _gutter = new MarkerMargin(_marker) { Width = 12, ClipToBounds = true, IsHitTestVisible = false };
        _editor.TextArea.LeftMargins.Add(_gutter);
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
            var annotations = new StackPanel { Spacing = PlayerTheme.SpacingSm };
            annotations.Children.Add(new TextBlock
            {
                Text = "Line notes", Foreground = PlayerTheme.TextPrimary,
                FontSize = PlayerTheme.CaptionSize, FontWeight = FontWeight.SemiBold
            });
            foreach (var annotation in element.Annotations)
                annotations.Children.Add(CreateAnnotation(annotation, activeLines.Any(range =>
                    range.Start <= annotation.Lines.End && annotation.Lines.Start <= range.End)));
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

    private Control CreateHeader(CodeElement element)
    {
        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"), ColumnSpacing = PlayerTheme.SpacingSm };
        header.Children.Add(new TextBlock
        {
            Text = element.Language == CodeLanguage.CSharp ? "C# example" : "Text example",
            Foreground = PlayerTheme.TextPrimary, FontWeight = FontWeight.SemiBold,
            FontSize = PlayerTheme.CaptionSize, VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = TextWrapping.Wrap
        });
        var state = new TextBlock
        {
            Text = "Read-only", Foreground = PlayerTheme.TextMuted,
            FontSize = PlayerTheme.MetadataSize, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap, MaxWidth = 152
        };
        ToolTip.SetTip(state, "An authored educational example; Intuvis does not execute it.");
        Grid.SetColumn(state, 1);
        header.Children.Add(state);
        var copy = new Button
        {
            Content = "Copy", Classes = { "quiet" },
            FontSize = PlayerTheme.CaptionSize, MinHeight = 28, MinWidth = 60,
            Padding = new Thickness(PlayerTheme.SpacingSm, PlayerTheme.SpacingXs)
        };
        AutomationProperties.SetName(copy, "Copy code");
        ToolTip.SetTip(copy, "Copy the full example");
        copy.Click += async (_, _) =>
        {
            try
            {
                var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
                if (clipboard is null) return;
                await clipboard.SetTextAsync(element.Source);
                copy.Content = "Copied";
                AutomationProperties.SetHelpText(copy, "Code copied to the clipboard.");
            }
            catch (Exception ex) when (ex is InvalidOperationException or System.Runtime.InteropServices.ExternalException)
            {
                copy.Content = "Retry";
                AutomationProperties.SetHelpText(copy, "The clipboard was unavailable.");
            }
        };
        Grid.SetColumn(copy, 2);
        header.Children.Add(copy);
        return new Border
        {
            Background = PlayerTheme.SurfaceElevated,
            BorderBrush = PlayerTheme.BorderSubtle, BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(PlayerTheme.SpacingMd, PlayerTheme.SpacingXs),
            Child = header
        };
    }

    private static IBrush AnnotationBrush(AnnotationCategory category) => category switch
    {
        AnnotationCategory.CompilerExample => PlayerTheme.Error,
        AnnotationCategory.RuntimeExample => PlayerTheme.Warning,
        _ => PlayerTheme.Information
    };

    private static Control CreateAnnotation(Annotation annotation, bool emphasized)
    {
        var category = annotation.Category switch
        {
            AnnotationCategory.CompilerExample => "Authored compiler error",
            AnnotationCategory.RuntimeExample => "Authored runtime exception",
            _ => "Note"
        };
        var lineLabel = annotation.Lines.Start == annotation.Lines.End
            ? $"Line {annotation.Lines.Start}" : $"Lines {annotation.Lines.Start}-{annotation.Lines.End}";
        var caption = $"{lineLabel} · {category}";
        var accent = emphasized && annotation.Category == AnnotationCategory.Note
            ? PlayerTheme.Accent : AnnotationBrush(annotation.Category);
        var surface = annotation.Category switch
        {
            AnnotationCategory.CompilerExample => PlayerTheme.ErrorSurface,
            AnnotationCategory.RuntimeExample => PlayerTheme.WarningNoteSurface,
            _ => emphasized ? PlayerTheme.AccentSurface : PlayerTheme.NoteSurface
        };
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
            Background = surface, BorderBrush = accent, BorderThickness = new Thickness(2, 0, 0, 0),
            CornerRadius = new CornerRadius(PlayerTheme.ControlCornerRadius),
            Padding = new Thickness(PlayerTheme.SpacingMd, PlayerTheme.SpacingSm),
            Child = detail
        };
    }

    public bool HasEmphasisChange => _marker.HasChange;

    protected override Size MeasureOverride(Size availableSize)
    {
        // Narrow panels wrap source visually while preserving the original lines
        // for selection, copying and annotation ranges.
        _editor.WordWrap = availableSize.Width < WrapBelowWidth;
        return base.MeasureOverride(availableSize);
    }

    private void FitEditorHeight(object? sender, EventArgs e)
    {
        // TextView knows the height of wrapped visual lines. Use that measure
        // within the editor's scroll budget, including its own padding.
        var height = Math.Clamp(Math.Ceiling(_editor.TextArea.TextView.DocumentHeight) + _editor.Padding.Top +
            _editor.Padding.Bottom + 6, 100, 420);
        if (_editor.Height != height) _editor.Height = height;
    }

    public void SetProgress(double progress)
    {
        _marker.Progress = Math.Clamp(progress, 0, 1);
        _editor.TextArea.TextView.InvalidateLayer(KnownLayer.Background);
        _gutter.InvalidateVisual();
    }

    public void Dispose()
    {
        _editor.TextArea.TextView.VisualLinesChanged -= FitEditorHeight;
        _editor.TextArea.TextView.BackgroundRenderers.Remove(_marker);
        _editor.TextArea.LeftMargins.Remove(_gutter);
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

        public double EmphasisAt(int line) => (_target.Contains(line), _previous.Contains(line)) switch
        {
            (true, true) => 1,
            (true, false) => Progress,
            (false, true) => 1 - Progress,
            _ => 0
        };

        public IBrush? AnnotationAt(int line) =>
            _annotations.TryGetValue(line, out var category) ? AnnotationBrush(category) : null;

        public IBrush AccentAt(double opacity) =>
            new SolidColorBrush(Color.FromArgb((byte)Math.Round(255 * opacity), _accent.R, _accent.G, _accent.B));

        public void Draw(TextView view, DrawingContext drawing)
        {
            if (!view.VisualLinesValid || view.Document is null) return;
            // Geometry is recomputed for rendered lines only, so markers stay attached
            // to source lines when the editor scrolls, resizes or changes step.
            foreach (var visual in view.VisualLines)
            {
                var amount = EmphasisAt(visual.FirstDocumentLine.LineNumber);
                if (amount <= 0) continue;
                var y = visual.VisualTop - view.ScrollOffset.Y;
                drawing.DrawRectangle(AccentAt(0.15 * amount), null, new Rect(0, y, view.Bounds.Width, visual.Height));
            }
        }
    }

    // Put line symbols next to the native line numbers so they never cover source glyphs.
    private sealed class MarkerMargin(LineMarker marker) : AbstractMargin
    {
        protected override void OnTextViewChanged(TextView? oldTextView, TextView? newTextView)
        {
            if (oldTextView is not null)
            {
                oldTextView.VisualLinesChanged -= Refresh;
                oldTextView.ScrollOffsetChanged -= Refresh;
            }
            base.OnTextViewChanged(oldTextView, newTextView);
            if (newTextView is not null)
            {
                newTextView.VisualLinesChanged += Refresh;
                newTextView.ScrollOffsetChanged += Refresh;
            }
            InvalidateVisual();
        }

        private void Refresh(object? sender, EventArgs e) => InvalidateVisual();

        public override void Render(DrawingContext context)
        {
            if (TextView is not { VisualLinesValid: true } view) return;
            foreach (var visual in view.VisualLines)
            {
                var line = visual.FirstDocumentLine.LineNumber;
                var y = visual.VisualTop - view.ScrollOffset.Y;
                var amount = marker.EmphasisAt(line);
                if (amount > 0)
                    context.DrawRectangle(marker.AccentAt(amount), null, new Rect(9, y, 3, visual.Height));
                if (marker.AnnotationAt(line) is { } annotation)
                    context.DrawEllipse(annotation, null, new Point(4, y + Math.Min(view.DefaultLineHeight, visual.Height) / 2), 2, 2);
            }
        }
    }
}


