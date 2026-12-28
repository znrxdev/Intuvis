namespace Intuvis.Desktop;

internal sealed record StartupRequest(string? Path, string? Error)
{
    internal static StartupRequest Parse(string[] args, string workingDirectory)
    {
        if (args.Length == 0) return new(null, null);
        if (args.Length != 2 || args[0] != "play" || string.IsNullOrWhiteSpace(args[1]))
            return new(null, "Usage: Intuvis play <local JSON file>");
        try { return new(System.IO.Path.GetFullPath(args[1], workingDirectory), null); }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        { return new(null, "The supplied file path is invalid."); }
    }
}

