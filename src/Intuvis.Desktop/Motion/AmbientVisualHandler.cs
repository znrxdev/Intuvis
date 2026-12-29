using Avalonia.Media;
using Avalonia.Rendering.Composition;

namespace Intuvis.Desktop.Motion;

// Compositor phases advance in elapsed time. Dropping a sample never causes
// catch-up renders or changes the speed of the wave.
internal abstract class AmbientVisualHandler(TimeSpan interval) : CompositionCustomVisualHandler
{
    private bool _active;
    private TimeSpan _started;
    private TimeSpan _lastFrame;

    public sealed override void OnMessage(object message)
    {
        if (message is bool active)
        {
            if (active == _active) return;
            _active = active;
            _started = _lastFrame = CompositionNow;
            if (active) RegisterForNextAnimationFrameUpdate();
        }
        else
        {
            SetPalette(message);
        }
        Invalidate();
    }

    public sealed override void OnAnimationFrameUpdate()
    {
        if (!_active) return;
        var now = CompositionNow;
        if (now - _lastFrame >= interval)
        {
            _lastFrame = now;
            Invalidate();
        }
        RegisterForNextAnimationFrameUpdate();
    }

    public sealed override void OnRender(ImmediateDrawingContext drawingContext)
    {
        if (_active) DrawFrame(drawingContext, (_lastFrame - _started).TotalSeconds);
    }

    protected abstract void SetPalette(object palette);
    protected abstract void DrawFrame(ImmediateDrawingContext drawingContext, double seconds);
}
