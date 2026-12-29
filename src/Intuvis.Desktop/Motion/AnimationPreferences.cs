using System.Security;
using System.Text.Json;
using Intuvis.Desktop.Visual;

namespace Intuvis.Desktop.Motion;

/// <summary>
/// Local, app-owned presentation preferences. Document inputs cannot select this
/// path or control the user's reading, focus or motion settings.
/// </summary>
internal sealed class AnimationPreferences
{
    private const int MaxSettingsBytes = 4096;
    private readonly string? _path;

    private AnimationPreferences(string? path, bool enabled, ReadingProfile? reading = null, bool guidedFocus = false, bool? ambient = null, ThemePreference theme = ThemePreference.Dark, bool? workspaceAmbient = null)
    {
        _path = path;
        Enabled = enabled;
        Reading = reading ?? ReadingProfile.Default;
        GuidedFocus = guidedFocus;
        AmbientEnabled = ambient ?? enabled;
        WorkspaceAmbientEnabled = workspaceAmbient ?? AmbientEnabled;
        Theme = theme;
    }

    public bool Enabled { get; private set; }
    public bool AmbientEnabled { get; private set; }
    public bool WorkspaceAmbientEnabled { get; private set; }
    public ThemePreference Theme { get; private set; }
    public ReadingProfile Reading { get; private set; }
    public bool GuidedFocus { get; private set; }

    public static AnimationPreferences Load(string? path = null)
    {
        // The experimental player uses its own preference file. An explicit
        // path (including the test harness) is always isolated from both apps.
        string? fullPath = null;
        try
        {
            if (path is null)
            {
                string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (string.IsNullOrWhiteSpace(local))
                    return new AnimationPreferences(null, true);
                path = Path.Combine(local, "Intuvis.Cognitive", "settings.json");
                if (!File.Exists(path))
                {
                    var stable = Load(Path.Combine(local, "Intuvis", "settings.json"));
                    return new AnimationPreferences(path, stable.Enabled);
                }
            }

            fullPath = Path.GetFullPath(path);
            if (!File.Exists(fullPath))
                return new AnimationPreferences(fullPath, true);

            using var input = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (input.Length > MaxSettingsBytes)
                return new AnimationPreferences(fullPath, true);

            // A bounded read also handles files modified concurrently while reading.
            byte[] buffer = new byte[MaxSettingsBytes + 1];
            int length = input.ReadAtLeast(buffer, buffer.Length, false);
            if (length > MaxSettingsBytes)
                return new AnimationPreferences(fullPath, true);

            using var document = JsonDocument.Parse(buffer.AsMemory(0, length));
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                return new AnimationPreferences(fullPath, true);

            var root = document.RootElement;
            bool enabled = ReadBoolean(root, "animationsEnabled", defaultValue: true);
            bool guidedFocus = ReadBoolean(root, "guidedFocus", defaultValue: false);
            var font = ReadChoice(root, "readingFont", ReadingProfile.Default.Font);
            var density = ReadChoice(root, "density", ReadingProfile.Default.Density);
            bool ambient = ReadBoolean(root, "ambientEnabled", enabled);
            return new AnimationPreferences(fullPath, enabled, new ReadingProfile(font, density), guidedFocus,
                ambient, ReadChoice(root, "theme", ThemePreference.Dark), ReadBoolean(root, "workspaceAmbientEnabled", ambient));
        }
        catch (Exception ex) when (IsFileOrFormatError(ex))
        {
            return new AnimationPreferences(fullPath, true);
        }
    }

    public bool TrySetEnabled(bool enabled, out string? error)
    {
        // Apply immediately even if persistence fails (for example a read-only home).
        Enabled = enabled;
        return TrySave(out error);
    }

    public bool TrySetAmbientEnabled(bool enabled, out string? error)
    {
        AmbientEnabled = enabled;
        return TrySave(out error);
    }

    public bool TrySetTheme(ThemePreference theme, out string? error)
    {
        if (!Enum.IsDefined(theme)) throw new ArgumentOutOfRangeException(nameof(theme));
        Theme = theme;
        return TrySave(out error);
    }

    public bool TrySetWorkspaceAmbientEnabled(bool enabled, out string? error)
    {
        WorkspaceAmbientEnabled = enabled;
        return TrySave(out error);
    }

    public bool TrySetReadingProfile(ReadingProfile reading, out string? error)
    {
        ArgumentNullException.ThrowIfNull(reading);
        if (!Enum.IsDefined(reading.Font) || !Enum.IsDefined(reading.Density))
            throw new ArgumentOutOfRangeException(nameof(reading));

        Reading = reading;
        return TrySave(out error);
    }

    public bool TrySetGuidedFocus(bool enabled, out string? error)
    {
        GuidedFocus = enabled;
        return TrySave(out error);
    }

    private bool TrySave(out string? error)
    {
        error = null;
        string? temporary = null;
        bool ownsTemporary = false;
        try
        {
            if (_path is null) throw new IOException("No local settings path.");
            string directory = Path.GetDirectoryName(_path) ?? throw new IOException("No settings directory.");
            Directory.CreateDirectory(directory);
            temporary = Path.Combine(directory, $".intuvis-settings-{Guid.NewGuid():N}.tmp");

            // Write next to the destination, flush, then replace using a single
            // same-directory move. A failed write leaves the original untouched.
            using (var output = new FileStream(temporary, FileMode.CreateNew,
                       FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
            {
                ownsTemporary = true;
                JsonSerializer.Serialize(output, new
                {
                    animationsEnabled = Enabled,
                    ambientEnabled = AmbientEnabled,
                    workspaceAmbientEnabled = WorkspaceAmbientEnabled,
                    theme = Theme.ToString(),
                    readingFont = Reading.Font.ToString(),
                    density = Reading.Density.ToString(),
                    guidedFocus = GuidedFocus
                });
                output.Flush(flushToDisk: true);
            }
            File.Move(temporary, _path, overwrite: true);
            return true;
        }
        catch (Exception ex) when (IsFileOrFormatError(ex))
        {
            error = "Could not save preferences. Changes apply for this session.";
            return false;
        }
        finally
        {
            if (temporary is not null && ownsTemporary)
            {
                try { File.Delete(temporary); }
                catch (Exception ex) when (IsFileOrFormatError(ex)) { }
            }
        }
    }

    private static bool ReadBoolean(JsonElement root, string name, bool defaultValue) =>
        root.TryGetProperty(name, out var value) && value.ValueKind is JsonValueKind.True or JsonValueKind.False
            ? value.GetBoolean() : defaultValue;

    private static T ReadChoice<T>(JsonElement root, string name, T defaultValue) where T : struct, Enum =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String &&
        Enum.TryParse<T>(value.GetString(), out var parsed) && Enum.IsDefined(parsed) &&
        string.Equals(value.GetString(), parsed.ToString(), StringComparison.Ordinal)
            ? parsed : defaultValue;

    private static bool IsFileOrFormatError(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or ArgumentException or
            NotSupportedException or SecurityException or JsonException;
}


