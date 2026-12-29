using Avalonia.Controls;
using Intuvis.Desktop.Motion;
using Intuvis.Desktop.Rendering;

namespace Intuvis.Desktop.Views;

internal sealed partial class PlayerWindow
{
    private AmbientMotion? _ambientMotion;
    private readonly WorkspaceAmbientView _workspaceAmbient = new();

    private void ConfigureAmbientMotion()
    {
        _ambientMotion = new AmbientMotion(this, _reading, () => _preferences.AmbientEnabled,
            _workspaceAmbient, () => _preferences.WorkspaceAmbientEnabled);
        if (OperatingSystem.IsWindows()) Win32Properties.AddWndProcHookCallback(this, OnNativeMotionSetting);
    }

    private nint OnNativeMotionSetting(nint handle, uint message, nint parameter, nint data, ref bool handled)
    {
        const uint settingsChanged = 0x001A;
        if (message == settingsChanged)
        {
            OnAmbientPreferenceChanged();
            if (!SemanticMotionAllowed) _view?.StopAndSettle();
        }
        return 0;
    }

    private void OnAmbientPreferenceChanged() => _ambientMotion?.Refresh();
}
