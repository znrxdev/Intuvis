using System.Security;
using System.Text.Json;

namespace Intuvis.Desktop.Motion;

/// <summary>
/// Local, app-owned presentation preference. Document inputs cannot select this
/// path or control the user's motion setting.
/// </summary>
internal sealed class AnimationPreferences
{
    private const int MaxSettingsBytes = 4096;
    private readonly string? _path;

    private AnimationPreferences(string? path, bool enabled)
    {
        _path = path;
        Enabled = enabled;
    }

    public bool Enabled { get; private set; }

    public static AnimationPreferences Load(string? path = null)
    {
        // Default to motion On on a fresh installation or unreadable settings file.
        string? fullPath = null;
        try
        {
            if (path is null)
            {
                string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (string.IsNullOrWhiteSpace(local))
                    return new AnimationPreferences(null, true);
                path = Path.Combine(local, "Intuvis", "settings.json");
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
            bool enabled = true;
            if (document.RootElement.ValueKind == JsonValueKind.Object &&
                document.RootElement.TryGetProperty("animationsEnabled", out var saved) &&
                saved.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                enabled = saved.GetBoolean();
            }

            return new AnimationPreferences(fullPath, enabled);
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
                JsonSerializer.Serialize(output, new { animationsEnabled = enabled });
                output.Flush(flushToDisk: true);
            }
            File.Move(temporary, _path, overwrite: true);
            return true;
        }
        catch (Exception ex) when (IsFileOrFormatError(ex))
        {
            error = "Could not save the animation preference. The change applies for this session.";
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

    private static bool IsFileOrFormatError(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or ArgumentException or
            NotSupportedException or SecurityException or JsonException;
}


