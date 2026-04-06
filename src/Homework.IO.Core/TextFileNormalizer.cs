using System.Text;

namespace Homework.IO.Core;

public sealed record NormalizationOptions(
    long MaxFileSizeBytes,
    string NewLine,
    bool StrictUtf8,
    bool SaveInvalidAsIs,
    string InvalidDirectory);

public sealed record FileNormalizationResult(
    string SourcePath,
    string DestinationPath,
    int LineCount,
    int RemovedTrailingSpaces,
    bool Skipped,
    bool InvalidUtf8,
    string Status,
    string? Message = null);

public static class TextFileNormalizer
{
    public static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: false);

    public static FileNormalizationResult NormalizeFile(string sourcePath, string destinationPath, NormalizationOptions options)
    {
        var fileInfo = new FileInfo(sourcePath);
        if (!fileInfo.Exists)
        {
            return new FileNormalizationResult(sourcePath, destinationPath, 0, 0, true, false, "missing", "File not found.");
        }

        if (fileInfo.Length > options.MaxFileSizeBytes)
        {
            return new FileNormalizationResult(sourcePath, destinationPath, 0, 0, true, false, "skipped", $"File is larger than limit: {fileInfo.Length} bytes.");
        }

        try
        {
            var encoding = options.StrictUtf8
                ? new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true)
                : new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: false);

            string text;
            using (var reader = new StreamReader(sourcePath, encoding, detectEncodingFromByteOrderMarks: true))
            {
                text = reader.ReadToEnd();
            }

            var normalized = NormalizeText(text, options.NewLine);
            AtomicWrite(destinationPath, normalized.Text);

            return new FileNormalizationResult(
                sourcePath,
                destinationPath,
                normalized.LineCount,
                normalized.RemovedTrailingSpaces,
                false,
                false,
                "normalized");
        }
        catch (DecoderFallbackException ex)
        {
            if (options.SaveInvalidAsIs)
            {
                Directory.CreateDirectory(options.InvalidDirectory);
                var invalidTarget = Path.Combine(options.InvalidDirectory, Path.GetFileName(sourcePath));
                File.Copy(sourcePath, invalidTarget, overwrite: true);
                return new FileNormalizationResult(sourcePath, invalidTarget, 0, 0, true, true, "invalid", ex.Message);
            }

            return new FileNormalizationResult(sourcePath, destinationPath, 0, 0, true, true, "invalid", ex.Message);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new FileNormalizationResult(sourcePath, destinationPath, 0, 0, true, false, "error", ex.Message);
        }
    }

    public static IReadOnlyList<FileNormalizationResult> NormalizeDirectory(string sourceDirectory, string destinationDirectory, NormalizationOptions options)
    {
        var results = new List<FileNormalizationResult>();
        foreach (var sourcePath in Directory.EnumerateFiles(sourceDirectory, "*.txt", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(sourceDirectory, sourcePath);
            var destinationPath = Path.Combine(destinationDirectory, relative);
            var result = NormalizeFile(sourcePath, destinationPath, options);
            results.Add(result);
        }

        return results;
    }

    public static void WriteCsvReport(string reportPath, IEnumerable<FileNormalizationResult> results)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(reportPath)!);
        using var writer = new StreamWriter(reportPath, false, Utf8NoBom);
        writer.WriteLine("path;line_count;removed_spaces;status;invalid_utf8;message");
        foreach (var item in results)
        {
            writer.WriteLine($"{Escape(item.SourcePath)};{item.LineCount};{item.RemovedTrailingSpaces};{item.Status};{item.InvalidUtf8};{Escape(item.Message ?? string.Empty)}");
        }
    }

    public static (string Text, int LineCount, int RemovedTrailingSpaces) NormalizeText(string text, string newLine)
    {
        var unified = text.Replace("\r\n", "\n").Replace('\r', '\n');
        var lines = unified.Split('\n');
        var removedSpaces = 0;

        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var trimmed = line.TrimEnd(' ', '\t');
            removedSpaces += line.Length - trimmed.Length;
            lines[i] = trimmed;
        }

        var resultText = string.Join(newLine, lines);
        return (resultText, lines.Length, removedSpaces);
    }

    private static void AtomicWrite(string destinationPath, string content)
    {
        var directory = Path.GetDirectoryName(destinationPath) ?? Directory.GetCurrentDirectory();
        Directory.CreateDirectory(directory);
        var tempPath = Path.Combine(directory, Path.GetRandomFileName() + ".tmp");

        File.WriteAllText(tempPath, content, Utf8NoBom);

        if (File.Exists(destinationPath))
        {
            File.Replace(tempPath, destinationPath, null);
        }
        else
        {
            File.Move(tempPath, destinationPath);
        }
    }

    private static string Escape(string value) => value.Replace(";", ",");
}
