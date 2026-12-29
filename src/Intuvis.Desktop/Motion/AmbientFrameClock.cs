using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Intuvis.Desktop.Rendering;

namespace Intuvis.Desktop.Motion;

// Ambient motion has a deliberately modest cadence, independent of the finite
// instructional clock. No timer or animation object is allocated per point.
internal sealed class AmbientFrameClock : IDisposable
{
    private readonly Window _window;
    private readonly ScrollViewer _reading;
    private readonly Func<bool> _enabled;
    private readonly WorkspaceAmbientView _workspace;
    private readonly Func<bool> _workspaceEnabled;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(33) };
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private IReadOnlyList<DiagramGridView> _grids = [];
    private readonly List<DiagramGridView> _visible = [];
    private bool _workspaceVisible;
    private double _lastWorkspaceUpdate;

    public AmbientFrameClock(Window window, ScrollViewer reading, Func<bool> enabled,
        WorkspaceAmbientView workspace, Func<bool> workspaceEnabled)
    {
        _window = window;
        _reading = reading;
        _enabled = enabled;
        _workspace = workspace;
        _workspaceEnabled = workspaceEnabled;
        _timer.Tick += Tick;
        _reading.LayoutUpdated += OnGeometryChanged;
        _reading.ScrollChanged += OnScrollChanged;
        _window.PropertyChanged += OnWindowPropertyChanged;
        _window.Activated += OnGeometryChanged;
    }

    public void SetGrids(IReadOnlyList<DiagramGridView> grids)
    {
        foreach (var grid in _visible) grid.SetPhase(0, false);
        _visible.Clear();
        _grids = grids;
        Refresh();
    }

    public void Refresh()
    {
        bool active = _window.IsVisible && _window.WindowState != WindowState.Minimized && _reading.IsEffectivelyVisible && MotionAccessibility.AllowsAnimations;
        bool enabled = active && _enabled();
        bool workspaceVisible = active && _workspaceEnabled() && _workspace.IsEffectivelyVisible && _workspace.Bounds.Height > 0;
        if (workspaceVisible != _workspaceVisible)
        {
            _workspaceVisible = workspaceVisible;
            _workspace.SetPhase(_clock.Elapsed.TotalSeconds, workspaceVisible);
        }
        foreach (var grid in _grids)
        {
            bool visible = enabled && grid.IsEffectivelyVisible && IntersectsViewport(grid);
            if (visible && !_visible.Contains(grid)) _visible.Add(grid);
            if (!visible && _visible.Remove(grid)) grid.SetPhase(0, false);
        }
        if (_visible.Count == 0 && !_workspaceVisible) _timer.Stop();
        else
        {
            var interval = TimeSpan.FromMilliseconds(_visible.Count > 0 ? 33 : 100);
            if (_timer.Interval != interval) _timer.Interval = interval;
            if (!_timer.IsEnabled) _timer.Start();
        }
    }

    private bool IntersectsViewport(DiagramGridView grid)
    {
        var start = grid.TranslatePoint(default, _reading);
        var end = grid.TranslatePoint(new Point(grid.Bounds.Width, grid.Bounds.Height), _reading);
        return start is { } a && end is { } b && b.X > a.X && b.Y > a.Y &&
            a.X < _reading.Bounds.Width && b.X > 0 && a.Y < _reading.Bounds.Height && b.Y > 0;
    }

    private void Tick(object? sender, EventArgs args)
    {
        if (!_window.IsVisible || _window.WindowState == WindowState.Minimized || !_reading.IsEffectivelyVisible ||
            !MotionAccessibility.AllowsAnimations) { Refresh(); return; }
        double elapsed = _clock.Elapsed.TotalSeconds;
        double phase = elapsed * 2 * Math.PI / 9;
        foreach (var grid in _visible) grid.SetPhase(phase, true);
        if (_workspaceVisible && elapsed - _lastWorkspaceUpdate >= 0.10)
        {
            _lastWorkspaceUpdate = elapsed;
            _workspace.SetPhase(elapsed, true);
        }
    }

    private void OnGeometryChanged(object? sender, EventArgs args) => Refresh();
    private void OnScrollChanged(object? sender, ScrollChangedEventArgs args) => Refresh();
    private void OnWindowPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.Property == Window.WindowStateProperty || args.Property == Avalonia.Visual.IsVisibleProperty) Refresh();
    }

    public void Dispose()
    {
        foreach (var grid in _visible) grid.SetPhase(0, false);
        _visible.Clear();
        _grids = [];
        _workspace.SetPhase(0, false);
        _timer.Stop();
        _timer.Tick -= Tick;
        _reading.LayoutUpdated -= OnGeometryChanged;
        _reading.ScrollChanged -= OnScrollChanged;
        _window.PropertyChanged -= OnWindowPropertyChanged;
        _window.Activated -= OnGeometryChanged;
    }
}
