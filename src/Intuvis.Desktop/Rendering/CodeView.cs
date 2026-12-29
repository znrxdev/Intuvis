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
    private IDisposable? _grammar;
    private readonly bool _hasGrammar;
    private readonly ReadingProfile _reading;
    private readonly Grid _body = new() { RowDefinitions = new RowDefinitions("Auto,Auto") };
    private readonly Border? _notes;
    private readonly List<AnnotationCue> _annotationCues = [];
    private readonly SolidColorBrush? _focusOutline;
    private readonly bool _wasEmphasized;
    private readonly bool _isEmphasized;
    private readonly int? _initialFocusLine;
    private bool _lateralAnnotations;
    private double _heightBudget = 420;

    public CodeView(CodeElement element, IEnumerable<CodeEmphasis> emphasis, IEnumerable<CodeEmphasis>? previous = null,
        ReadingProfile? reading = null, bool guidedFocus = false)
    {
        _reading = reading ?? ReadingProfile.Default;
        _editor = new TextEditor
        {
            FontFamily = PlayerTheme.CodeFont,
            FontSize = _reading.CodeSize,
            IsReadOnly = true,
            ShowLineNumbers = true,
            LineNumbersForeground = PlayerTheme.TextMuted,
            LineNumbersMargin = new Thickness(10, 0, 8, 0),
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Text = element.Source,
            VerticalAlignment = VerticalAlignment.Top,
            Background = PlayerTheme.CodeSurface,
            Foreground = PlayerTheme.Text,
            Padding = new Thickness(0, 8, 12, 8)
        };
        _editor.Options.LineHeightFactor = _reading.CodeLineHeightFactor;
        _editor.Options.HighlightCurrentLine = false; // The authored emphasis is the only active line.
        _editor.Options.AllowScrollBelowDocument = false;
        _editor.Options.EnableHyperlinks = false;
        _editor.Options.EnableEmailHyperlinks = false;
        _editor.TextArea.SelectionBrush = PlayerTheme.AccentSurface;
        _editor.TextArea.SelectionForeground = PlayerTheme.Text;
        _editor.TextArea.CaretBrush = PlayerTheme.Accent;
        _editor.Height = Math.Clamp(_editor.LineCount * _reading.CodeSize * 1.7 + 18, 100, _heightBudget);
        _editor.TextArea.TextView.VisualLinesChanged += FitEditorHeight;

        var activeLines = emphasis.Select(item => item.Lines).ToArray();
        var priorLines = previous?.Select(item => item.Lines).ToArray() ?? activeLines;
        _isEmphasized = activeLines.Length > 0;
        _wasEmphasized = priorLines.Length > 0;
        _marker = new LineMarker(activeLines, priorLines, element.Annotations, guidedFocus);
        _gutter = new MarkerMargin(_marker) { Width = element.Annotations.IsEmpty ? 9 : 34, ClipToBounds = true, IsHitTestVisible = false };
        _editor.TextArea.LeftMargins.Add(_gutter);
        _editor.TextArea.TextView.BackgroundRenderers.Add(_marker);

        _hasGrammar = element.Language == CodeLanguage.CSharp;
        InstallGrammar();

        var stack = new StackPanel();
        stack.Children.Add(CreateHeader(element));
        _body.Children.Add(_editor);
        if (!element.Annotations.IsEmpty)
        {
            var annotations = new StackPanel { Spacing = PlayerTheme.SpacingSm };
            annotations.Children.Add(new TextBlock
            {
                Text = "Line notes", Foreground = PlayerTheme.TextPrimary,
                FontFamily = _reading.FontFamily, FontSize = _reading.CaptionSize, FontWeight = FontWeight.SemiBold
            });
            int number = 0;
            foreach (var annotation in element.Annotations)
                annotations.Children.Add(CreateAnnotation(annotation, ++number,
                    Intersects(annotation, activeLines), Intersects(annotation, priorLines)));
            _notes = new Border
            {
                Background = PlayerTheme.Surface,
                BorderBrush = PlayerTheme.BorderSubtle,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(PlayerTheme.SpacingMd, PlayerTheme.SpacingMd),
                Child = annotations,
                VerticalAlignment = VerticalAlignment.Top
            };
            Grid.SetRow(_notes, 1);
            _body.Children.Add(_notes);
        }
        stack.Children.Add(_body);
        Child = stack;
        ClipToBounds = true;
        CornerRadius = new CornerRadius(PlayerTheme.CornerRadius);
        BorderThickness = new Thickness(1);
        BorderBrush = PlayerTheme.BorderSubtle;
        Background = PlayerTheme.CodeSurface;
        if (guidedFocus)
        {
            _focusOutline = new SolidColorBrush(FocusCue.PanelColor(_isEmphasized));
            BorderBrush = _focusOutline;
            if (_isEmphasized)
            {
                AutomationProperties.SetHelpText(this, "Contains source lines highlighted in this step.");
                _initialFocusLine = activeLines.Min(range => range.Start);
                LayoutUpdated += RevealInitialFocus;
            }
        }
        PlayerTheme.Changed += RefreshTheme;
    }

    private void InstallGrammar()
    {
        if (!_hasGrammar) return;
        _grammar?.Dispose();
        var theme = new ObsidianCodeTheme();
        var installation = _editor.InstallTextMate(theme);
        _grammar = installation;
        try { installation.SetGrammar(theme.CSharpScope); }
        catch { installation.Dispose(); throw; }
    }

    private void RefreshTheme()
    {
        InstallGrammar();
        SetProgress(_marker.Progress);
        _editor.TextArea.TextView.Redraw();
    }

    private static bool Intersects(Annotation annotation, IEnumerable<LineRange> lines) =>
        lines.Any(range => range.Start <= annotation.Lines.End && annotation.Lines.Start <= range.End);

    private Control CreateHeader(CodeElement element)
    {
        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"), ColumnSpacing = PlayerTheme.SpacingSm };
        header.Children.Add(new TextBlock
        {
            Text = element.Language == CodeLanguage.CSharp ? "C# example" : "Text example",
            Foreground = PlayerTheme.TextPrimary, FontWeight = FontWeight.SemiBold,
            FontFamily = _reading.FontFamily, FontSize = _reading.CaptionSize, VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = TextWrapping.Wrap
        });
        var state = new TextBlock
        {
            Text = "Read-only", Foreground = PlayerTheme.TextMuted,
            FontFamily = _reading.FontFamily, FontSize = _reading.CaptionSize - 1,
            VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap, MaxWidth = 152
        };
        ToolTip.SetTip(state, "An authored educational example; Intuvis does not execute it.");
        Grid.SetColumn(state, 1);
        header.Children.Add(state);
        var copy = new Button
        {
            Content = "Copy", Classes = { "quiet" },
            FontSize = _reading.CaptionSize, MinHeight = 28, MinWidth = 60,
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

    private Control CreateAnnotation(Annotation annotation, int number, bool emphasized, bool previouslyEmphasized)
    {
        var category = annotation.Category switch
        {
            AnnotationCategory.CompilerExample => "Authored compiler error",
            AnnotationCategory.RuntimeExample => "Authored runtime exception",
            _ => "Note"
        };
        var lineLabel = annotation.Lines.Start == annotation.Lines.End
            ? $"Line {annotation.Lines.Start}" : $"Lines {annotation.Lines.Start}-{annotation.Lines.End}";
        var caption = $"{number} · {lineLabel} · {category}";
        var accent = emphasized && annotation.Category == AnnotationCategory.Note
            ? PlayerTheme.Accent : AnnotationBrush(annotation.Category);
        var surface = annotation.Category switch
        {
            AnnotationCategory.CompilerExample => PlayerTheme.ErrorSurface,
            AnnotationCategory.RuntimeExample => PlayerTheme.WarningNoteSurface,
            _ => emphasized ? PlayerTheme.AccentSurface : PlayerTheme.NoteSurface
        };
        var detail = new StackPanel { Spacing = PlayerTheme.SpacingXs };
        var accentBrush = new SolidColorBrush(FocusCue.ColorOf(accent));
        var surfaceBrush = new SolidColorBrush(FocusCue.ColorOf(surface));
        var heading = new TextBlock
        {
            Text = caption, Foreground = accentBrush, FontFamily = _reading.FontFamily, FontSize = _reading.CaptionSize - 1,
            FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap
        };
        var link = new Button { Content = heading, Classes = { "quiet" }, Padding = default,
            MinHeight = 24, HorizontalContentAlignment = HorizontalAlignment.Left, HorizontalAlignment = HorizontalAlignment.Stretch };
        AutomationProperties.SetName(link, $"Go to annotation {number}, {lineLabel}");
        ToolTip.SetTip(link, $"Reveal {lineLabel.ToLowerInvariant()} in the source");
        link.Click += (_, _) => _editor.ScrollToLine(annotation.Lines.Start);
        detail.Children.Add(link);
        if (annotation.Identifier is not null)
            detail.Children.Add(new SelectableTextBlock
            {
                Text = annotation.Identifier, FontFamily = PlayerTheme.CodeFont,
                FontSize = _reading.CodeSize, Foreground = PlayerTheme.Text,
                TextWrapping = TextWrapping.Wrap
            });
        detail.Children.Add(new SelectableTextBlock
        {
            Text = annotation.Message, FontFamily = _reading.FontFamily,
            FontSize = _reading.AnnotationSize, LineHeight = _reading.AnnotationLineHeight,
            Foreground = PlayerTheme.Text, TextWrapping = TextWrapping.Wrap
        });
        var card = new Border
        {
            Background = surfaceBrush, BorderBrush = accentBrush, BorderThickness = new Thickness(2, 0, 0, 0),
            CornerRadius = new CornerRadius(PlayerTheme.ControlCornerRadius),
            Padding = new Thickness(PlayerTheme.SpacingMd, PlayerTheme.SpacingSm),
            Child = detail
        };
        _annotationCues.Add(new AnnotationCue(accentBrush, surfaceBrush, previouslyEmphasized, emphasized, annotation.Category));
        if (emphasized)
            AutomationProperties.SetHelpText(card, "Relates to highlighted source lines.");
        return card;
    }

    public bool HasEmphasisChange => _marker.HasChange;

    protected override Size MeasureOverride(Size availableSize)
    {
        // Narrow panels wrap source visually while preserving the original lines
        // for selection, copying and annotation ranges.
        var width = availableSize.Width;
        if (_notes is not null)
        {
            double threshold = 900 + 22 * (_reading.CodeSize - 15) + 15 * (_reading.AnnotationSize - 14);
            bool lateral = double.IsFinite(width) && width >= threshold;
            if (lateral != _lateralAnnotations)
            {
                _lateralAnnotations = lateral;
                _body.RowDefinitions = new RowDefinitions(lateral ? "Auto" : "Auto,Auto");
                _body.ColumnDefinitions = new ColumnDefinitions(lateral ? "*,Auto" : "*");
                Grid.SetRow(_notes, lateral ? 0 : 1);
                Grid.SetColumn(_notes, lateral ? 1 : 0);
                _notes.BorderThickness = lateral ? new Thickness(1, 0, 0, 0) : new Thickness(0, 1, 0, 0);
            }
            if (lateral)
            {
                double noteWidth = Math.Clamp(width * 0.32, 280, 460);
                if (_notes.Width != noteWidth) _notes.Width = noteWidth;
                width -= noteWidth;
            }
            else if (!double.IsNaN(_notes.Width)) _notes.Width = double.NaN;
        }
        _editor.WordWrap = width < WrapBelowWidth * _reading.CodeSize / 15;
        return base.MeasureOverride(availableSize);
    }

    public void UpdateViewport(double height, bool immersive)
    {
        var portion = _reading.Density switch
        {
            PresentationDensity.Compact => 0.55,
            PresentationDensity.Immersive => 0.72,
            _ => 0.65
        };
        double budget = Math.Clamp(height * (portion + (immersive ? 0.10 : 0)), 180, 920);
        if (_heightBudget == budget) return;
        _heightBudget = budget;
        FitEditorHeight(null, EventArgs.Empty);
    }

    private void FitEditorHeight(object? sender, EventArgs e)
    {
        // TextView knows the height of wrapped visual lines. Use that measure
        // within the editor's scroll budget, including its own padding.
        double documentHeight = _editor.TextArea.TextView.DocumentHeight;
        if (documentHeight <= 0) documentHeight = _editor.LineCount * _reading.CodeSize * 1.7;
        var height = Math.Clamp(Math.Ceiling(documentHeight) + _editor.Padding.Top +
            _editor.Padding.Bottom + 6, 100, _heightBudget);
        if (_editor.Height != height) _editor.Height = height;
    }

    public void SetProgress(double progress)
    {
        _marker.Progress = Math.Clamp(progress, 0, 1);
        foreach (var cue in _annotationCues)
        {
            var amount = (cue.Previous ? 1d : 0d) + ((cue.Target ? 1d : 0d) - (cue.Previous ? 1d : 0d)) * _marker.Progress;
            cue.Accent.Color = cue.Category == AnnotationCategory.Note
                ? FocusCue.Mix(PlayerTheme.Information, PlayerTheme.Accent, amount) : FocusCue.ColorOf(AnnotationBrush(cue.Category));
            cue.Surface.Color = cue.Category switch
            {
                AnnotationCategory.CompilerExample => FocusCue.ColorOf(PlayerTheme.ErrorSurface),
                AnnotationCategory.RuntimeExample => FocusCue.ColorOf(PlayerTheme.WarningNoteSurface),
                _ => FocusCue.Mix(PlayerTheme.NoteSurface, PlayerTheme.AccentSurface, amount)
            };
        }
        if (_focusOutline is not null)
            _focusOutline.Color = FocusCue.Mix(FocusCue.PanelColor(_wasEmphasized),
                FocusCue.PanelColor(_isEmphasized), _marker.Progress);
        _editor.TextArea.TextView.InvalidateLayer(KnownLayer.Background);
        _gutter.InvalidateVisual();
    }

    public void Dispose()
    {
        PlayerTheme.Changed -= RefreshTheme;
        _editor.TextArea.TextView.VisualLinesChanged -= FitEditorHeight;
        LayoutUpdated -= RevealInitialFocus;
        _editor.TextArea.TextView.BackgroundRenderers.Remove(_marker);
        _editor.TextArea.LeftMargins.Remove(_gutter);
        _grammar?.Dispose();
    }

    private void RevealInitialFocus(object? sender, EventArgs e)
    {
        var view = _editor.TextArea.TextView;
        if (!view.VisualLinesValid || view.Bounds.Height <= 0 || _initialFocusLine is not { } line) return;
        // Only guide the initial authored focus. Subsequent manual scrolling
        // stays entirely under the learner's control.
        LayoutUpdated -= RevealInitialFocus;
        if (!view.VisualLines.Any(visual => visual.FirstDocumentLine.LineNumber == line))
            _editor.ScrollToLine(line);
    }

    private sealed record AnnotationCue(SolidColorBrush Accent, SolidColorBrush Surface, bool Previous, bool Target, AnnotationCategory Category);

    private sealed class LineMarker : IBackgroundRenderer
    {
        private readonly HashSet<int> _target;
        private readonly HashSet<int> _previous;
        private readonly Dictionary<int, AnnotationCategory> _annotations;
        private readonly bool _guidedFocus;
        private readonly Dictionary<int, string> _numbers = [];
        public bool HasChange => !_target.SetEquals(_previous);
        public double Progress { get; set; } = 1;
        public KnownLayer Layer => KnownLayer.Background;

        public LineMarker(IEnumerable<LineRange> ranges, IEnumerable<LineRange>? previous,
            IEnumerable<Annotation> annotations, bool guidedFocus)
        {
            _guidedFocus = guidedFocus;
            _target = Expand(ranges);
            _previous = previous is null ? _target : Expand(previous);
            _annotations = new Dictionary<int, AnnotationCategory>();
            int number = 0;
            foreach (var annotation in annotations)
            {
                number++;
                foreach (int line in Enumerable.Range(annotation.Lines.Start, annotation.Lines.End - annotation.Lines.Start + 1))
                {
                    // Prefer a semantic example marker if multiple annotations share a line.
                    if (!_annotations.TryGetValue(line, out var existing) || annotation.Category > existing)
                        _annotations[line] = annotation.Category;
                    _numbers[line] = _numbers.TryGetValue(line, out var old) ? old.EndsWith('+') ? old : old + "+" : number.ToString();
                }
            }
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

        public string? NumberAt(int line) => _numbers.GetValueOrDefault(line);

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
                double targetOpacity = PlayerTheme.IsLight ? (_guidedFocus ? 0.14 : 0.10) : (_guidedFocus ? 0.24 : 0.18);
                using var opacity = drawing.PushOpacity(targetOpacity * amount);
                drawing.DrawRectangle(PlayerTheme.Accent, null, new Rect(0, y, view.Bounds.Width, visual.Height));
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
                {
                    using var opacity = context.PushOpacity(amount);
                    context.DrawRectangle(PlayerTheme.Accent, null, new Rect(Math.Max(0, Bounds.Width - 3), y, 3, visual.Height));
                }
                if (marker.AnnotationAt(line) is { } annotation && marker.NumberAt(line) is { } number)
                {
                    var text = new FormattedText(number, System.Globalization.CultureInfo.CurrentUICulture,
                        FlowDirection.LeftToRight, new Typeface(PlayerTheme.CodeFont), 10,
                        amount > 0 ? PlayerTheme.Accent : annotation);
                    context.DrawText(text, new Point(2, y + Math.Max(0, (view.DefaultLineHeight - text.Height) / 2)));
                }
            }
        }
    }
}


