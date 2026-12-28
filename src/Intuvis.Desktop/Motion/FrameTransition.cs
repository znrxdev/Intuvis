using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;

namespace Intuvis.Desktop.Motion;

/// <summary>
/// A single finite presentation transition driven only by native animation-frame
/// callbacks. The consumer receives one eased scalar, shared by every visual effect.
/// Create, start, stop, and dispose on the UI thread.
/// </summary>
internal sealed class FrameTransition : IDisposable
{
    private readonly Control _owner;
    private readonly TimeSpan _duration;
    private readonly Action<double> _setProgress;
    private int _generation;
    private bool _disposed;

    public FrameTransition(Control owner, TimeSpan duration, Action<double> setProgress)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(setProgress);
        _owner = owner;
        _duration = duration;
        _setProgress = setProgress;
        _owner.DetachedFromVisualTree += OnDetached;
    }

    public bool IsRunning { get; private set; }

    public void Start()
    {
        if (_disposed) return;

        Cancel();
        var topLevel = TopLevel.GetTopLevel(_owner);
        if (topLevel is null || _duration <= TimeSpan.Zero)
        {
            _setProgress(1);
            return;
        }

        int generation = _generation;
        IsRunning = true;
        var clock = Stopwatch.StartNew();
        _setProgress(0);

        // Callbacks cannot be removed from the native queue. Generations ensure
        // a delayed callback from an old view never updates replacement content.
        void Tick(TimeSpan _)
        {
            if (_disposed || !IsRunning || generation != _generation)
                return;
            if (!ReferenceEquals(TopLevel.GetTopLevel(_owner), topLevel))
            {
                Cancel();
                return;
            }

            double elapsed = clock.Elapsed.TotalMilliseconds / _duration.TotalMilliseconds;
            double t = Math.Clamp(elapsed, 0, 1);
            if (t >= 1)
            {
                IsRunning = false;
                _setProgress(1);
                return;
            }

            // A restrained ease-out responds quickly and lands at zero velocity.
            // Every concurrent effect receives exactly the same bounded scalar.
            double remaining = 1 - t;
            _setProgress(1 - remaining * remaining * (1 + 0.5 * t));
            if (!_disposed && IsRunning && generation == _generation)
            {
                _owner.InvalidateVisual(); // Finite native sampling even for identical snapshots.
                topLevel.RequestAnimationFrame(Tick);
            }
        }

        if (!_disposed && IsRunning && generation == _generation)
        {
            _owner.InvalidateVisual(); // Finite native sampling even for identical snapshots.
            topLevel.RequestAnimationFrame(Tick);
        }
    }

    public void StopAndSettle()
    {
        if (_disposed) return;
        Cancel();
        _setProgress(1);
    }

    private void Cancel()
    {
        ++_generation;
        IsRunning = false;
    }

    private void OnDetached(object? sender, VisualTreeAttachmentEventArgs args) => Cancel();

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Cancel();
        _owner.DetachedFromVisualTree -= OnDetached;
    }
}




