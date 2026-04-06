using Homework.IO.Core;

var argsList = args.ToList();
if (argsList.Count == 0)
{
    PrintHelp();
    return;
}

try
{
    switch (argsList[0].ToLowerInvariant())
    {
        case "normalize":
            RunNormalize(argsList);
            break;
        case "config":
            RunConfig(argsList);
            break;
        case "products":
            RunProducts(argsList);
            break;
        case "profiles":
            RunProfiles(argsList);
            break;
        case "watch":
            RunWatcher(argsList);
            break;
        default:
            PrintHelp();
            break;
    }
}
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or InvalidOperationException)
{
    Console.WriteLine($"Error: {ex.Message}");
}

static void RunNormalize(List<string> args)
{
    var source = args.ElementAtOrDefault(1) ?? "input";
    var destination = args.ElementAtOrDefault(2) ?? "output";
    var lineMode = args.Contains("--crlf") ? "\r\n" : "\n";
    var strict = args.Contains("--strict");
    var invalidDir = Path.Combine(destination, "invalid");

    var options = new NormalizationOptions(10 * 1024 * 1024, lineMode, strict, true, invalidDir);
    if (File.Exists(source))
    {
        var target = Path.Combine(destination, Path.GetFileName(source));
        var result = TextFileNormalizer.NormalizeFile(source, target, options);
        Console.WriteLine($"Lines: {result.LineCount}, removed spaces: {result.RemovedTrailingSpaces}, status: {result.Status}");
        return;
    }

    var results = TextFileNormalizer.NormalizeDirectory(source, destination, options);
    TextFileNormalizer.WriteCsvReport(Path.Combine(destination, "report.csv"), results);
    foreach (var item in results)
    {
        Console.WriteLine($"{item.SourcePath} -> {item.Status}");
    }
}

static void RunConfig(List<string> args)
{
    var path = args.ElementAtOrDefault(1) ?? Path.Combine("data", "appsettings.txt");
    var settings = new Dictionary<string, string>
    {
        ["APP_NAME"] = "Homework.IO",
        ["MODE"] = "demo",
        ["UPDATED_UTC"] = DateTime.UtcNow.ToString("O")
    };

    var result = ConfigUpdater.UpdateAtomically(path, settings);
    Console.WriteLine(result.Message);
    if (!string.IsNullOrWhiteSpace(result.BackupPath))
    {
        Console.WriteLine($"Backup: {result.BackupPath}");
    }
}

static void RunProducts(List<string> args)
{
    var action = args.ElementAtOrDefault(1) ?? "read";
    var path = args.ElementAtOrDefault(2) ?? Path.Combine("data", "products.bin");

    if (action == "write")
    {
        var version = args.Contains("--v2") ? 2 : 1;
        var products = new List<Product>
        {
            new(1, 19.99, "Notebook", "Office"),
            new(2, 7.50, "Pen", "Office"),
            new(3, 250.00, "Keyboard", "Hardware")
        };
        ProductBinaryStore.Write(path, products, version, args.Contains("--big-endian"));
        Console.WriteLine($"Written {products.Count} products to {path}");
        return;
    }

    foreach (var product in ProductBinaryStore.Read(path))
    {
        Console.WriteLine($"#{product.Id} {product.Name} {product.Price:F2} Category={product.Category}");
    }
}

static void RunProfiles(List<string> args)
{
    var action = args.ElementAtOrDefault(1) ?? "save";
    var path = args.ElementAtOrDefault(2) ?? Path.Combine("data", "profile.json");

    if (action == "save")
    {
        var profile = new UserProfile
        {
            Id = 1,
            FullName = "Ivan Petrenko",
            Email = "ivan@example.com",
            RegisteredUtc = DateTimeOffset.UtcNow,
            IsInternal = true,
            Phone = "+380000000000"
        };

        var result = UserProfileJsonStore.SaveProfile(path, profile);
        Console.WriteLine(result.Message);
        return;
    }

    if (action == "save-list")
    {
        var profiles = new List<UserProfile>
        {
            new() { Id = 1, FullName = "Ivan Petrenko", Email = "ivan@example.com", RegisteredUtc = DateTimeOffset.UtcNow, Phone = "+3801" },
            new() { Id = 2, FullName = "Anna Kovalenko", Email = "anna@example.com", RegisteredUtc = DateTimeOffset.UtcNow, Phone = "+3802" }
        };
        var result = UserProfileJsonStore.SaveProfiles(path, profiles);
        Console.WriteLine(result.Message);
        return;
    }

    if (action == "load-list")
    {
        foreach (var profile in UserProfileJsonStore.LoadProfiles(path))
        {
            PrintProfile(profile);
        }

        return;
    }

    PrintProfile(UserProfileJsonStore.LoadProfile(path));
}

static void PrintProfile(UserProfile profile)
{
    Console.WriteLine($"Id={profile.Id}");
    Console.WriteLine($"FullName={profile.FullName}");
    Console.WriteLine($"Email={profile.Email}");
    Console.WriteLine($"RegisteredUtc={profile.RegisteredUtc.ToUniversalTime():O}");
    Console.WriteLine($"Phone={profile.Phone}");
    if (profile.Extra is { Count: > 0 })
    {
        foreach (var item in profile.Extra)
        {
            Console.WriteLine($"extra: {item.Key} = {item.Value}");
        }
    }
}

static void RunWatcher(List<string> args)
{
    var root = args.ElementAtOrDefault(1) ?? Path.Combine(Environment.CurrentDirectory, "sandbox");
    var inbox = Path.Combine(root, "inbox");
    var processed = Path.Combine(root, "processed");
    var errors = Path.Combine(root, "errors");

    Directory.CreateDirectory(inbox);
    Directory.CreateDirectory(processed);
    Directory.CreateDirectory(errors);

    using var watcher = new CsvInboxWatcher(inbox, processed, errors, includeSubdirectories: true);
    watcher.Start();
    Console.WriteLine("Watcher is running. Press Enter to stop.");
    Console.ReadLine();
    watcher.FlushDailyReport(Path.Combine(errors, $"daily-{DateTime.UtcNow:yyyyMMdd}.csv"));
}

static void PrintHelp()
{
    Console.WriteLine("Commands:");
    Console.WriteLine("  normalize <source> <dest> [--lf|--crlf] [--strict]");
    Console.WriteLine("  config <path>");
    Console.WriteLine("  products <write|read> <path> [--v2] [--big-endian]");
    Console.WriteLine("  profiles <save|load|save-list|load-list> <path>");
    Console.WriteLine("  watch <sandboxRoot>");
}
