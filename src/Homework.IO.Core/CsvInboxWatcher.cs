using System.Collections.Concurrent;
using System.Text;
using System.Timers;

namespace Homework.IO.Core;

public sealed class CsvInboxWatcher : IDisposable
{
    private readonly FileSystemWatcher _watcher;
    private readonly string _sandboxRoot;
    private readonly string _processedDirectory;
    private readonly string _errorDirectory;
    private readonly ConcurrentDictionary<string, System.Timers.Timer> _timers = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _dailyReport = [];

    public CsvInboxWatcher(string inboxDirectory, string processedDirectory, string errorDirectory, bool includeSubdirectories)
    {
        _sandboxRoot = Path.GetFullPath(Path.GetDirectoryName(inboxDirectory) ?? inboxDirectory);
        _processedDirectory = CanonicalizeInsideSandbox(processedDirectory);
        _errorDirectory = CanonicalizeInsideSandbox(errorDirectory);
        Directory.CreateDirectory(_processedDirectory);
        Directory.CreateDirectory(_errorDirectory);

        _watcher = new FileSystemWatcher(CanonicalizeInsideSandbox(inboxDirectory), "*.csv")
        {
            IncludeSubdirectories = includeSubdirectories,
            EnableRaisingEvents = false,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.CreationTime
        };

        _watcher.Created += OnSignal;
        _watcher.Changed += OnSignal;
    }

    public void Start() => _watcher.EnableRaisingEvents = true;

    public void Stop() => _watcher.EnableRaisingEvents = false;

    public void Dispose()
    {
        Stop();
        _watcher.Created -= OnSignal;
        _watcher.Changed -= OnSignal;
        _watcher.Dispose();
        foreach (var timer in _timers.Values)
        {
            timer.Dispose();
        }
    }

    public void FlushDailyReport(string reportPath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(reportPath)!);
        File.WriteAllLines(reportPath, _dailyReport, Encoding.UTF8);
    }

    private void OnSignal(object sender, FileSystemEventArgs e)
    {
        var path = e.FullPath;
        var timer = _timers.AddOrUpdate(
            path,
            _ => CreateTimer(path),
            (_, old) =>
            {
                old.Stop();
                old.Start();
                return old;
            });

        timer.Stop();
        timer.Start();
    }

    private System.Timers.Timer CreateTimer(string path)
    {
        var timer = new System.Timers.Timer(500)
        {
            AutoReset = false
        };

        timer.Elapsed += (_, _) => ProcessPath(path);
        return timer;
    }

    private void ProcessPath(string originalPath)
    {
        try
        {
            var path = CanonicalizeInsideSandbox(originalPath);
            if (!File.Exists(path) || !path.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var result = TryMoveWithRetry(path);
            _dailyReport.Add($"{DateTime.UtcNow:O};{path};{result.NewPath};{result.Status}");
        }
        catch (Exception ex)
        {
            var logPath = Path.Combine(_errorDirectory, "errors.log");
            File.AppendAllText(logPath, $"{DateTime.UtcNow:O} {originalPath} {ex.Message}{Environment.NewLine}");
            _dailyReport.Add($"{DateTime.UtcNow:O};{originalPath};;error");
        }
    }

    private (string NewPath, string Status) TryMoveWithRetry(string path)
    {
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                var newName = $"{Path.GetFileNameWithoutExtension(path)}-{DateTime.UtcNow:yyyyMMdd}.csv";
                var targetPath = Path.Combine(_processedDirectory, newName);
                if (File.Exists(targetPath))
                {
                    targetPath = Path.Combine(_processedDirectory, $"{Path.GetFileNameWithoutExtension(path)}-{DateTime.UtcNow:yyyyMMddHHmmssfff}.csv");
                }

                File.Move(path, targetPath);
                return (targetPath, "processed");
            }
            catch (IOException) when (attempt < 3)
            {
                Thread.Sleep(attempt * 300);
            }
            catch (UnauthorizedAccessException) when (attempt < 3)
            {
                Thread.Sleep(attempt * 300);
            }
        }

        throw new IOException("File remained locked after retries.");
    }

    private string CanonicalizeInsideSandbox(string path)
    {
        var full = Path.GetFullPath(path);
        if (!full.StartsWith(_sandboxRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Path is outside of sandbox.");
        }

        return full;
    }
}
