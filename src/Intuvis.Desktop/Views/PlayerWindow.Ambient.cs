using Intuvis.Desktop.Motion;
using Intuvis.Desktop.Rendering;

namespace Intuvis.Desktop.Views;

internal sealed partial class PlayerWindow
{
    private AmbientFrameClock? _ambientClock;
    private readonly WorkspaceAmbientView _workspaceAmbient = new();

    private void ConfigureAmbientMotion() => _ambientClock = new AmbientFrameClock(this, _reading,
        () => _preferences.AmbientEnabled, _workspaceAmbient, () => _preferences.WorkspaceAmbientEnabled);

    private void OnAmbientPreferenceChanged() => _ambientClock?.Refresh();
}
