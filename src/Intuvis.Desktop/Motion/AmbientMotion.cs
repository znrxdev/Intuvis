using Avalonia;
using Avalonia.Controls;
using Intuvis.Desktop.Rendering;

namespace Intuvis.Desktop.Motion;

// Window-owned visibility and preference policy. The compositor drives frames;
// UI callbacks run only for changes to layout, lifecycle and settings.
internal sealed class AmbientMotion : IDisposable
{
    private readonly Window _window;
    private readonly ScrollViewer _reading;
    private readonly Func<bool> _diagramEnabled;
    private readonly WorkspaceAmbientView _workspace;
    private readonly Func<bool> _workspaceEnabled;
    private IReadOnlyList<DiagramGridView> _grids = [];
    private readonly HashSet<DiagramGridView> _visible = [];
    private bool _workspaceVisible;

    public AmbientMotion(Window window, ScrollViewer reading, Func<bool> diagramEnabled,
        WorkspaceAmbientView workspace, Func<bool> workspaceEnabled)
    {
        _window = window;
        _reading = reading;
        _diagramEnabled = diagramEnabled;
        _workspace = workspace;
        _workspaceEnabled = workspaceEnabled;
        _reading.LayoutUpdated += OnLayout;
        _reading.ScrollChanged += OnScroll;
        _window.PropertyChanged += OnWindowPropertyChanged;
        _window.Activated += OnLayout;
    }

    public void SetGrids(IReadOnlyList<DiagramGridView> grids)
    {
        foreach (var grid in _visible) grid.SetActive(false);
        _visible.Clear();
        _grids = grids;
        Refresh();
    }

    public void Refresh()
    {
        bool active = _window.IsVisible && _window.WindowState != WindowState.Minimized &&
            _reading.IsEffectivelyVisible && MotionAccessibility.AllowsAnimations;
        bool workspaceVisible = active && _workspaceEnabled() && _workspace.IsEffectivelyVisible && _workspace.Bounds.Height > 0;
        if (workspaceVisible != _workspaceVisible)
        {
            _workspaceVisible = workspaceVisible;
            _workspace.SetActive(workspaceVisible);
        }

        bool diagramEnabled = active && _diagramEnabled();
        foreach (var grid in _grids)
        {
            bool visible = diagramEnabled && grid.IsEffectivelyVisible && IntersectsViewport(grid);
            if (visible ? _visible.Add(grid) : _visible.Remove(grid)) grid.SetActive(visible);
        }
    }

    private bool IntersectsViewport(DiagramGridView grid)
    {
        var start = grid.TranslatePoint(default, _reading);
        var end = grid.TranslatePoint(new Point(grid.Bounds.Width, grid.Bounds.Height), _reading);
        return start is { } a && end is { } b && b.X > a.X && b.Y > a.Y &&
            a.X < _reading.Bounds.Width && b.X > 0 && a.Y < _reading.Bounds.Height && b.Y > 0;
    }

    private void OnLayout(object? sender, EventArgs args) => Refresh();
    private void OnScroll(object? sender, ScrollChangedEventArgs args) => Refresh();

    private void OnWindowPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.Property == Window.WindowStateProperty || args.Property == Avalonia.Visual.IsVisibleProperty) Refresh();
    }

    public void Dispose()
    {
        foreach (var grid in _visible) grid.SetActive(false);
        _visible.Clear();
        _grids = [];
        _workspace.SetActive(false);
        _workspaceVisible = false;
        _reading.LayoutUpdated -= OnLayout;
        _reading.ScrollChanged -= OnScroll;
        _window.PropertyChanged -= OnWindowPropertyChanged;
        _window.Activated -= OnLayout;
    }
}
