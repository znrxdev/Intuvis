using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Intuvis.Core;
using Intuvis.Desktop.Rendering;
using Intuvis.Desktop.Visual;

namespace Intuvis.Desktop.Views;

internal sealed partial class PlayerWindow
{
    private readonly Button _refocus = ActionButton("Refocus", "quiet");
    private Flyout? _refocusFlyout;
    private ResolvedState? _lastTransitionFrom;

    private void ConfigureRefocus()
    {
        ToolTip.SetTip(_refocus, "Recover the current learning context (Ctrl+R)");
        _refocusFlyout = new Flyout
        {
            Placement = PlacementMode.BottomEdgeAlignedRight,
            FlyoutPresenterClasses = { "player-settings" }
        };
        _refocusFlyout.Opening += (_, _) =>
        {
            _view?.StopAndSettle();
            _refocusFlyout.Content = BuildRefocusContent();
        };
        _refocus.Flyout = _refocusFlyout;
    }

    private Control BuildRefocusContent()
    {
        var panel = new StackPanel { Width = 300, Spacing = PlayerTheme.SpacingMd };
        var title = Label(PlayerTheme.SectionSize, PlayerTheme.TextPrimary, FontWeight.SemiBold);
        title.Text = "Refocus";
        AutomationProperties.SetHeadingLevel(title, 2);
        panel.Children.Add(title);
        if (_session is not { } session) return panel;

        var current = session.Current;
        var documentTitle = Label(PlayerTheme.CaptionSize, PlayerTheme.TextSecondary);
        documentTitle.Text = session.Document.Title;
        panel.Children.Add(documentTitle);
        var concept = Label(18, PlayerTheme.TextPrimary, FontWeight.SemiBold);
        concept.Text = current.Slide.Title;
        panel.Children.Add(concept);
        var position = Label(PlayerTheme.CaptionSize, PlayerTheme.Accent);
        position.Text = $"Slide {current.SlideIndex + 1} of {session.Document.Slides.Length} · Step {current.StepIndex + 1} of {current.Slide.Steps.Length}";
        panel.Children.Add(position);

        // v1 has no objective field. Offer the authored visible heading or prose
        // as a context cue, with no interpretation or synthesized summary.
        var visibleText = current.Slide.Elements.OfType<TextElement>()
            .Where(element => current.IsVisible(element.Id)).ToArray();
        var cue = visibleText.FirstOrDefault(element => element.Role == TextRole.Heading)
            ?? visibleText.FirstOrDefault(element => element.Role == TextRole.Body)
            ?? visibleText.FirstOrDefault();
        if (cue is not null)
        {
            var excerpt = Label(PlayerTheme.ControlSize, PlayerTheme.TextPrimary);
            excerpt.Text = Excerpt(cue.Text, 240);
            excerpt.LineHeight = 22;
            panel.Children.Add(excerpt);
        }

        var emphasis = current.Step.Emphasis.Select(item => DescribeEmphasis(current, item)).ToArray();
        if (emphasis.Length > 0)
        {
            var label = Label(PlayerTheme.CaptionSize, PlayerTheme.TextSecondary, FontWeight.SemiBold);
            label.Text = "Emphasized in this step";
            panel.Children.Add(label);
            var targets = new SelectableTextBlock
            {
                Text = string.Join("\n", emphasis),
                FontSize = PlayerTheme.ControlSize,
                Foreground = PlayerTheme.Accent,
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 21
            };
            panel.Children.Add(new Border
            {
                Background = PlayerTheme.AccentSurface,
                Padding = new Thickness(PlayerTheme.SpacingMd),
                CornerRadius = new CornerRadius(PlayerTheme.ControlCornerRadius),
                Child = targets
            });
        }

        var replay = ActionButton("Replay last transition", "quiet");
        replay.IsEnabled = SemanticMotionAllowed && _lastTransitionFrom is not null;
        ToolTip.SetTip(replay, "Replay the previous adjacent transition without changing the selected step");
        replay.Click += (_, _) =>
        {
            _refocusFlyout?.Hide();
            ReplayLastTransition();
        };
        var resume = ActionButton("Return to lesson", "primary");
        resume.Click += (_, _) => { _refocusFlyout?.Hide(); _reading.Focus(); };
        panel.Children.Add(replay);
        panel.Children.Add(resume);
        return new ScrollViewer
        {
            Content = panel, MaxHeight = Math.Max(200, Math.Min(540, ClientSize.Height - 130)),
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
    }

    private static string DescribeEmphasis(ResolvedState state, Emphasis emphasis)
    {
        var element = state.Slide.Elements.Single(item => item.Id == emphasis.ElementId);
        return emphasis switch
        {
            CodeEmphasis code when element is CodeElement source =>
                $"Code · {FormatRange(code.Lines)}: {Excerpt(source.Source.Split('\n')[code.Lines.Start - 1].Trim(), 90)}",
            NodeEmphasis node when element is DiagramElement diagram =>
                $"Diagram · {diagram.Nodes.Single(item => item.Id == node.NodeId).Text}",
            _ => element.Id
        };
    }

    private static string FormatRange(LineRange lines) => lines.Start == lines.End
        ? $"Line {lines.Start}" : $"Lines {lines.Start}–{lines.End}";

    private static string Excerpt(string text, int limit)
    {
        // Avoid splitting a surrogate pair at the display boundary.
        if (text.Length <= limit) return text;
        return text[..(char.IsHighSurrogate(text[limit - 1]) ? limit - 1 : limit)].TrimEnd() + "…";
    }

    private void ReplayLastTransition()
    {
        if (!SemanticMotionAllowed || _session is not { } session || _lastTransitionFrom is not { } previous) return;
        try
        {
            ApplyView(CreatePresentationView(session.Current, previous, animate: true), session, preserveReadingOffset: true);
            _reading.Focus();
        }
        catch (Exception)
        {
            ShowError("Could not replay this transition.");
        }
    }
}
