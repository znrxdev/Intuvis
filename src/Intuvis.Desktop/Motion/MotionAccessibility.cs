using System.Runtime.InteropServices;

namespace Intuvis.Desktop.Motion;

internal static class MotionAccessibility
{
    public static bool AllowsAnimations => !OperatingSystem.IsWindows() ||
        !SystemParametersInfo(0x1042, 0, out var enabled, 0) || enabled != 0;

    [DllImport("user32.dll", SetLastError = false)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfo(uint action, uint parameter, out int value, uint flags);
}
