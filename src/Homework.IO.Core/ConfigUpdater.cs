using System.Text;

namespace Homework.IO.Core;

public static class ConfigUpdater
{
    private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

    public static void WriteExclusive(string path, IEnumerable<KeyValuePair<string, string>> settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path) ?? Directory.GetCurrentDirectory());
        using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
        using var writer = new StreamWriter(stream, Utf8NoBom);
        foreach (var pair in settings)
        {
            writer.WriteLine($"{pair.Key}={pair.Value}");
        }

        writer.Flush();
        stream.Flush(true);
    }

    public static (bool Success, string BackupPath, string Message) UpdateAtomically(string path, IEnumerable<KeyValuePair<string, string>> settings, int retryCount = 3)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path) ?? Directory.GetCurrentDirectory());
        var tempPath = path + ".tmp";
        var backupPath = path + ".bak";

        return ExecuteWithRetry(() =>
        {
            using (var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.Read))
            using (var writer = new StreamWriter(stream, Utf8NoBom))
            {
                foreach (var pair in settings)
                {
                    writer.WriteLine($"{pair.Key}={pair.Value}");
                }

                writer.Flush();
                stream.Flush(true);
            }

            if (File.Exists(path))
            {
                File.Replace(tempPath, path, backupPath, ignoreMetadataErrors: true);
                return (true, backupPath, "Configuration replaced successfully.");
            }

            File.Move(tempPath, path);
            return (true, backupPath, "Configuration created successfully.");
        }, retryCount);
    }

    private static (bool Success, string BackupPath, string Message) ExecuteWithRetry(Func<(bool Success, string BackupPath, string Message)> action, int retryCount)
    {
        for (var attempt = 1; attempt <= retryCount; attempt++)
        {
            try
            {
                return action();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                if (attempt == retryCount)
                {
                    return (false, string.Empty, ex.Message);
                }

                Thread.Sleep(attempt * 250);
            }
        }

        return (false, string.Empty, "Unknown error.");
    }
}
