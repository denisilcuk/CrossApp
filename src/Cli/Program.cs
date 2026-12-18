using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Core;
using Core.Abstractions;
using Core.Configuration;
using Core.Reports;
using Core.Services;
using Core.Storage;
using Microsoft.Extensions.Configuration;

Console.OutputEncoding = Encoding.UTF8;

// Конфігурація: appsettings.json → appsettings.{env}.json → user-secrets → змінні CROSSAPP_ → аргументи --ключ=значення.
var envName = Environment.GetEnvironmentVariable("CROSSAPP_ENVIRONMENT") ?? "Development";
var config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
    .AddJsonFile($"appsettings.{envName}.json", optional: true)
    .AddUserSecrets(Assembly.GetExecutingAssembly(), optional: true)
    .AddEnvironmentVariables(prefix: "CROSSAPP_")
    .AddCommandLine(Array.FindAll(args, a => a.StartsWith("--", StringComparison.Ordinal) && a.Contains('=')))
    .Build();
var options = config.Get<AppOptions>() ?? new AppOptions();

// Проста змінна CROSSAPP_DATA_PATH перекриває розділ Storage.
var legacy = Environment.GetEnvironmentVariable("CROSSAPP_DATA_PATH");
var storage = new StorageOptions
{
    Root = options.Storage.Root,
    DataPath = string.IsNullOrWhiteSpace(legacy) ? options.Storage.DataPath : legacy,
    FileName = options.Storage.FileName,
};
string dataPath = storage.ResolveFullPath(AppContext.BaseDirectory);

// Composition root: єдине місце, де створюються конкретні класи.
bool useFile = args.Contains("--file");
ICatalogStore store = useFile
    ? new FileCatalogStore(dataPath)
    : new InMemoryCatalogStore(SampleData.Products());
var service = new CatalogService(store);

var positional = Array.FindAll(args, a => !a.StartsWith("--", StringComparison.Ordinal));
var command = positional.FirstOrDefault() ?? "report-top";

try
{
    return await RunAsync();
}
catch (JsonException ex)
{
    Console.WriteLine($"Файл даних пошкоджено ({dataPath}): {ex.Message}");
    return 4;
}

async Task<int> RunAsync()
{
    switch (command)
    {
        case "report-top":
            Print(ReportService.TopByQuantity(service.All(), 5));
            break;
        case "report-low":
            Print(ReportService.LowStock(service.All(), 10));
            break;
        case "report-groups":
            var groups = ReportService.ByUnit(service.All());
            if (groups.Count == 0)
                Console.WriteLine(" (порожньо)");
            foreach (var g in groups)
                Console.WriteLine($" {g.Key,-4} позицій: {g.Count,3}  сумарно: {g.TotalQuantity,6}");
            break;
        case "report-sum":
            var t = ReportService.Totals(service.All());
            Console.WriteLine($" позицій {t.Items}, всього {t.Total}, середнє {t.Average:F2}, макс {t.Max}");
            break;
        case "deferred":
            Demos.Deferred(service);
            break;
        case "demo":
            Console.WriteLine($"Сховище: {store.GetType().Name}");
            Demos.Events(service);
            break;
        case "import":
            var importPath = positional.Length > 1
                ? positional[1]
                : Path.Combine(AppContext.BaseDirectory, "seed", "sample.json");
            return await ImportAsync(service, importPath, args);
        case "config":
            PrintConfig(options, dataPath, config["Integration:ApiKey"]);
            break;
        case "export":
            PrintConfig(options, dataPath, config["Integration:ApiKey"]);
            var target = new FileCatalogStore(dataPath);
            foreach (var p in service.All())
            {
                if (target.GetById(p.Id) is null)
                    target.Add(p);
                else
                    target.Update(p);
            }
            Console.WriteLine($"Експортовано записів: {target.List().Count}.");
            break;
        default:
            Console.WriteLine("report-top | report-low | report-groups | report-sum | deferred | demo | import [шлях] [--timeout=мс] | config | export  [--file]");
            break;
    }

    return 0;
}

static async Task<int> ImportAsync(CatalogService service, string path, string[] args)
{
    using var cts = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };

    // Для демонстрації таймауту: --timeout=0 скасовує імпорт одразу.
    var timeoutArg = args.FirstOrDefault(a => a.StartsWith("--timeout=", StringComparison.Ordinal));
    if (timeoutArg is not null)
    {
        if (!int.TryParse(timeoutArg["--timeout=".Length..], NumberStyles.Integer, CultureInfo.InvariantCulture, out var ms) || ms < 0)
        {
            Console.WriteLine($"Невірний таймаут '{timeoutArg}': очікую ціле число мілісекунд ≥ 0.");
            return 5;
        }
        cts.CancelAfter(TimeSpan.FromMilliseconds(ms));
    }

    try
    {
        var added = await service.ImportAsync(new JsonCatalogImporter(), path, cts.Token);
        Console.WriteLine($"Імпортовано записів: {added}");
        return 0;
    }
    catch (OperationCanceledException)
    {
        Console.WriteLine("Імпорт скасовано.");
        return 2;
    }
    catch (DomainException ex)
    {
        Console.WriteLine($"Дані відхилено: {ex.Message}");
        return 3;
    }
    catch (JsonException ex)
    {
        Console.WriteLine($"Файл імпорту пошкоджено ({Path.GetFullPath(path)}): {ex.Message}");
        return 4;
    }
    catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
    {
        Console.WriteLine($"Файл не знайдено: {Path.GetFullPath(path)}");
        return 1;
    }
}

static void PrintConfig(AppOptions options, string dataPath, string? apiKey)
{
    Console.WriteLine($"Середовище   : {options.EnvironmentName}");
    Console.WriteLine($"Рівень логів : {options.Logging.MinimumLevel}");
    Console.WriteLine($"Одиниця      : {options.Warehouse.DefaultUnit}");
    Console.WriteLine($"Файл даних   : {dataPath}");
    // Секрет не друкуємо — лише факт наявності.
    Console.WriteLine(apiKey is null ? "ApiKey       : не заданий" : $"ApiKey       : присутній, довжина {apiKey.Length}");
}

static void Print(IReadOnlyList<StockLine> lines)
{
    if (lines.Count == 0)
        Console.WriteLine(" (порожньо)");
    foreach (var l in lines)
        Console.WriteLine($" {l.Sku,-10} {l.Name,-32} {l.Quantity,6} {l.Unit}");
}
