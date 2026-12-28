using System.Text;

namespace Intuvis.Desktop.Import;

internal static class LocalInput
{
    internal const int MaxBytes = Intuvis.Core.PresentationLimits.DocumentBytes;
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    // Read at most the limit plus one byte, not an unbounded file or its metadata alone.
    public static async Task<ReadOnlyMemory<byte>> ReadFileAsync(string path, CancellationToken token)
    {
        if (!Path.IsPathFullyQualified(path) || path.StartsWith(@"\\") ||
            path.StartsWith("//", StringComparison.Ordinal) || new Uri(path).IsUnc)
            throw new IOException("Choose a local file rather than a network path.");
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
            8192, FileOptions.Asynchronous | FileOptions.SequentialScan);
        var buffer = new byte[MaxBytes + 1];
        var count = 0;
        while (count < buffer.Length)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(count), token).ConfigureAwait(false);
            if (read == 0) break;
            count += read;
        }
        if (count > MaxBytes) throw new InvalidDataException("The JSON document exceeds 2 MiB.");
        return buffer.AsMemory(0, count);
    }

    public static ReadOnlyMemory<byte> EncodeClipboard(string text)
    {
        if (text.Length > MaxBytes || StrictUtf8.GetByteCount(text) > MaxBytes)
            throw new InvalidDataException("The clipboard JSON exceeds 2 MiB in UTF-8.");
        return StrictUtf8.GetBytes(text);
    }
}


